using System.Data;
using System.Numerics;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Npgsql;
using TradeCore.Application.FinancialArithmetic.Envelopes;
using TradeCore.Application.FinancialArithmetic.Reservations;
using TradeCore.Infrastructure.Persistence.G02;

namespace TradeCore.IntegrationTests;

[CollectionDefinition("TradeCore isolated M06",DisableParallelization=true)]
public sealed class IsolatedM06Collection { }

// Explicit opt-in owner-authorized fixture. No legacy configuration or old5432.
internal static class IsolatedM06Fixture
{
    private static string PinsPath=>Environment.GetEnvironmentVariable("TRADECORE_M06_ISOLATED_PINS") ?? throw new InvalidOperationException("Explicit isolated pins required.");
    internal static string EvidenceDirectory=>Environment.GetEnvironmentVariable("TRADECORE_M06_A5_EVIDENCE") ?? throw new InvalidOperationException("Explicit new A5 evidence directory required.");
    private static NpgsqlConnectionStringBuilder Settings(string login)
    {
        using var pins=JsonDocument.Parse(File.ReadAllText(PinsPath));
        if(pins.RootElement.GetProperty("systemIdentifier").GetString()!="7716663408440891312" ||
            pins.RootElement.GetProperty("UserSecretsId").GetString()!="tradecore-m06-isolated-01a24d51")throw new InvalidOperationException("Wrong isolated run.");
        var config=new ConfigurationBuilder().AddUserSecrets("tradecore-m06-isolated-01a24d51").Build();
        var password=config["TradeCore:Phase5:IsolatedM06:Credentials:"+login] ?? throw new InvalidOperationException("Dedicated credential required.");
        return new(){Host="localhost",Port=55435,Database="tradecore_paper_test",Username=login,Password=password,Timeout=5,CommandTimeout=15,
            Pooling=false,Multiplexing=false,Enlist=false,SslMode=SslMode.VerifyFull,SslNegotiation=SslNegotiation.Postgres,
            RequireAuth="ScramSHA256",GssEncryptionMode=GssEncryptionMode.Disable,SearchPath="public,pg_temp",
            Options=IsolatedPaperTestTargetData.FixedStartupOptions,RootCertificate=IsolatedPaperTestTargetData.CertificateDirectory+"/ca.crt",
            SslCertificate=IsolatedPaperTestTargetData.CertificateDirectory+"/"+login+".crt",SslKey=IsolatedPaperTestTargetData.CertificateDirectory+"/"+login+".key"};
    }
    internal static IsolatedPaperTestTargetData Target(string login)=>TargetCore(login,"::1");
    internal static IsolatedPaperTestTargetData TargetIPv4ForTransportFault(string login)=>TargetCore(login,"127.0.0.1");
    private static IsolatedPaperTestTargetData TargetCore(string login,string expectedAddress)
    {
        using var doc=JsonDocument.Parse(File.ReadAllText(PinsPath));var p=doc.RootElement;
        var identity=new IsolatedPaperTestTargetData.IdentityData("7716663408440891312",p.GetProperty("databaseOid").GetUInt32(),
            p.GetProperty("logins").GetProperty(login).GetUInt32(),"tradecore_paper_test",login,login,expectedAddress,55435,
            IsolatedPaperTestTargetData.DataDirectory,180007,true,false,false,false,false,false,true,true,"on");
        var credentials=Settings(login);
        var input=new NpgsqlConnectionStringBuilder{Host="localhost",Port=55435,Database="tradecore_paper_test",Username=login,
            Password=credentials.Password,Timeout=5,CommandTimeout=15};
        return IsolatedPaperTestTargetData.CreateData(IsolatedPaperTestTargetData.ProfileName,IsolatedPaperTestTargetData.RunTag,input.ConnectionString,identity);
    }
    internal static async Task<NpgsqlConnection> BootstrapAsync()
    {
        var db=new NpgsqlConnection(Settings("tradecore_m06_bootstrap").ConnectionString);
        try
        {
            await db.OpenAsync();
            await using var proof=new NpgsqlCommand("""
                SELECT (SELECT system_identifier::text FROM pg_control_system())='7716663408440891312'
                  AND current_setting('data_directory')=@directory AND inet_server_port()=55435 AND current_database()='tradecore_paper_test'
                  AND current_setting('server_version_num')='180007' AND session_user='tradecore_m06_bootstrap' AND current_user=session_user
                  AND (SELECT datdba=(SELECT oid FROM pg_roles WHERE rolname=session_user) FROM pg_database WHERE datname=current_database())
                  AND (SELECT ssl FROM pg_stat_ssl WHERE pid=pg_backend_pid()) AND current_setting('fsync')='on'
                  AND current_setting('full_page_writes')='on' AND current_setting('synchronous_commit')='on'
                """,db);
            proof.Parameters.AddWithValue("directory",IsolatedPaperTestTargetData.DataDirectory);
            Assert.True((bool)(await proof.ExecuteScalarAsync())!);return db;
        }
        catch { await db.DisposeAsync();throw; }
    }
    internal static async Task<NpgsqlConnection> MigratorAsync()
    {
        var db=new NpgsqlConnection(Settings("tradecore_paper_test_migrator").ConnectionString);
        try
        {
            await db.OpenAsync();await using var proof=new NpgsqlCommand("""
                SELECT (tc_test.cluster_pins_v1()->>'system_identifier')='7716663408440891312'
                  AND (tc_test.cluster_pins_v1()->>'data_directory')=@directory AND inet_server_port()=55435
                  AND current_database()='tradecore_paper_test' AND session_user='tradecore_paper_test_migrator' AND current_user=session_user
                  AND current_setting('server_version_num')='180007' AND (SELECT ssl FROM pg_stat_ssl WHERE pid=pg_backend_pid())
                  AND (SELECT rolcanlogin AND NOT (rolsuper OR rolcreaterole OR rolcreatedb OR rolreplication OR rolbypassrls OR rolinherit)
                    FROM pg_roles WHERE rolname=session_user)
                """,db);proof.Parameters.AddWithValue("directory",IsolatedPaperTestTargetData.DataDirectory);
            Assert.True((bool)(await proof.ExecuteScalarAsync())!);return db;
        }
        catch {await db.DisposeAsync();throw;}
    }
    internal static async Task InstallAsync()
    {
        var sql=string.Join("\n",G02RetentionAttemptSql.Install,G02RetentionOutcomeSql.Install,G02RetentionAttemptGuardSql.Install,
            G02RetentionOperatorAuthoritySql.Install,G02RetentionOperatorAuthoritySql.ReceiptReader,
            G02RetentionAdminApplicationAuthoritySql.Authority,G02RetentionAdminApplicationAuthoritySql.ReceiptReader,
            G02RetentionAdminSqlSyntaxRemediation.Definitions,G02RetentionAdminApplicationSql.Definitions);
        Directory.CreateDirectory(EvidenceDirectory);
        var bytes=System.Text.Encoding.UTF8.GetBytes(sql);var hash=Convert.ToHexString(SHA256.HashData(bytes));
        var artifact=Path.Combine(EvidenceDirectory,"m06-composed.sql");Assert.False(File.Exists(artifact));await File.WriteAllBytesAsync(artifact,bytes);
        await using var db=await BootstrapAsync();
        await using(var absent=new NpgsqlCommand("SELECT to_regprocedure('tc_finance.retention_admin_decision_probe_v1(uuid,uuid,uuid,uuid,bytea,bytea,bytea,uuid,uuid)') IS NULL",db))
            Assert.True((bool)(await absent.ExecuteScalarAsync())!);
        await using var tx=await db.BeginTransactionAsync(IsolationLevel.Serializable);
        await using(var roles=new NpgsqlCommand("""
            REVOKE TEMP ON DATABASE tradecore_paper_test FROM PUBLIC;
            GRANT tradecore_financial_test_runtime TO tradecore_financial_test_service WITH ADMIN FALSE, INHERIT TRUE, SET FALSE;
            GRANT tradecore_financial_admin TO tradecore_financial_test_operator WITH ADMIN FALSE, INHERIT TRUE, SET FALSE;
            SET LOCAL ROLE tradecore_paper_ledger_owner;
            """,db,tx))await roles.ExecuteNonQueryAsync();
        await using(var install=new NpgsqlCommand(sql,db,tx){CommandTimeout=60})await install.ExecuteNonQueryAsync();
        await using(var grants=new NpgsqlCommand($"""
            GRANT USAGE ON SCHEMA tc_finance TO tradecore_financial_test_service,tradecore_financial_test_operator;
            GRANT EXECUTE ON FUNCTION tc_finance.retention_admin_application_authority_v1(uuid,uuid,uuid),
              tc_finance.retention_admin_application_receipt_v1(uuid,uuid,uuid,uuid,bytea,bytea,bytea,uuid,uuid),
              tc_finance.retention_admin_decision_probe_v1(uuid,uuid,uuid,uuid,bytea,bytea,bytea,uuid,uuid),
              tc_finance.apply_retention_admin_committed_v1(uuid,uuid,uuid,uuid,uuid,bytea,bytea,bytea,uuid,uuid,bytea)
              TO tradecore_financial_admin;
            GRANT EXECUTE ON FUNCTION tc_finance.capture_retention_v1(uuid,uuid,uuid,uuid,uuid),
              tc_finance.load_retention_v1(uuid,uuid,uuid,uuid,bytea,bytea),{G02RetentionStageSql.Signature},
              tc_finance.charge_retention_attempt_v1(uuid,uuid,uuid,uuid,bytea,bytea,timestamptz,timestamptz,bigint,uuid),
              tc_finance.observe_retention_attempt_v1(uuid,uuid,uuid,uuid,bytea,bytea,bytea) TO tradecore_financial_test_runtime;
            """,db,tx))await grants.ExecuteNonQueryAsync();
        await tx.CommitAsync();
        await File.WriteAllTextAsync(Path.Combine(EvidenceDirectory,"installed.json"),JsonSerializer.Serialize(new{sha256=hash,status="AUTHOR installed only",utc=DateTimeOffset.UtcNow}));
    }

    internal sealed record OriginalFixture(G02FinancialBootstrapFixture Seed,RetentionAttemptStart Original,Guid Admin)
    {
        internal TrustedRetentionResolutionIdentity Current=>new(Original.Context.Owner,Admin,Seed.Deployment,Seed.Writer);
    }

    internal sealed record NewAttemptInput(G02FinancialBootstrapFixture Seed,RetentionAttemptStart Original)
    {
        internal TrustedRetentionResolutionIdentity Current=>new(Original.Context.Owner,Seed.Principal,Seed.Deployment,Seed.Writer);
    }

    internal static async Task<NewAttemptInput> NewAttemptAsync()
    {
        Directory.CreateDirectory(EvidenceDirectory);G02FinancialBootstrapFixture f;
        await using(var bootstrap=await BootstrapAsync())
        {
            await using var tx=await bootstrap.BeginTransactionAsync(IsolationLevel.Serializable);
            f=await G02FinancialBootstrapFixture.Seed(bootstrap,tx);await tx.CommitAsync();
        }
        await File.WriteAllTextAsync(Path.Combine(EvidenceDirectory,"a7-seed-"+f.Identity.Owner.AccountId.ToString("N")+".json"),
            JsonSerializer.Serialize(new{owner=f.Identity.Owner,f.Deployment,f.Principal,f.Writer,f.Generation,f.Grant,status="synthetic bootstrap committed; no retention attempt yet"}));
        var command=f.RetainCommand();var encoded=f.EnvelopeFor(command);
        await using var service=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
        await using var capture=await service.BeginSerializableAsync();
        await using var read=f.Command(service.Connection,capture,"SELECT tc_finance.capture_retention_v1(@u,@a,@v,@rid,@op)::text");read.Parameters.AddWithValue("op",command.OperationId);
        using var root=JsonDocument.Parse((string)(await read.ExecuteScalarAsync())!);
        var envelope=WriterEnvelopeCodec.Decode(encoded.Bytes.AsSpan(),new(f.Identity.Owner.UserId,f.Identity.Owner.AccountId,f.Identity.Owner.VenueAccountId),new(WriterEnvelopeCodec.OperationWork));
        var materialized=RetentionSnapshotMaterializer.Decode(root.RootElement,f.Identity.Owner,envelope.Work.Cumulative);
        var context=new TrustedRetainContext(f.Identity.Owner,f.Principal,f.Deployment,f.Writer,f.Generation,f.Grant,17,command.OperationId,materialized.Authority);
        var original=RetentionAttemptStart.Create(context,Guid.NewGuid(),command.EvaluationUtc,encoded.Bytes,command,envelope.Work.Cumulative,WriterEnvelopeCodec.OperationWork*3);
        await capture.CommitAsync();
        await File.WriteAllTextAsync(Path.Combine(EvidenceDirectory,"a7-input-"+command.OperationId.ToString("N")+".json"),
            JsonSerializer.Serialize(new{original=Convert.ToBase64String(original.Encode()),originalSha256=Convert.ToHexString(SHA256.HashData(original.Encode())),operation=command.OperationId,
                status="untrusted immutable original DATA only; no charge acknowledgement or permit"}));
        return new(f,original);
    }

    internal static async Task<OriginalFixture> OriginalAsync(bool priorReceipt=true)
    {
        Directory.CreateDirectory(EvidenceDirectory);
        await using var bootstrap=await BootstrapAsync();G02FinancialBootstrapFixture f;
        await using(var tx=await bootstrap.BeginTransactionAsync(IsolationLevel.Serializable))
        {f=await G02FinancialBootstrapFixture.Seed(bootstrap,tx);await tx.CommitAsync();}
        await File.WriteAllTextAsync(Path.Combine(EvidenceDirectory,"seed-"+f.Identity.Owner.AccountId.ToString("N")+".json"),
            JsonSerializer.Serialize(new{owner=f.Identity.Owner,f.Deployment,f.Principal,f.Writer,f.Generation,f.Grant,status="synthetic bootstrap committed before service capture; later steps may fail"}));
        var command=f.RetainCommand();var encoded=f.EnvelopeFor(command);
        RetentionSnapshotMaterializer.Materialized initial;RetentionAttemptStart start;
        await using(var service=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service")))
        {
            await using var tx=await service.BeginSerializableAsync();
            await using(var query=f.Command(service.Connection,tx,"SELECT tc_finance.capture_retention_v1(@u,@a,@v,@rid,@op)::text"))
            {
                query.Parameters.AddWithValue("op",command.OperationId);using var doc=JsonDocument.Parse((string)(await query.ExecuteScalarAsync())!);
                var envelope=WriterEnvelopeCodec.Decode(encoded.Bytes.AsSpan(),new(f.Identity.Owner.UserId,f.Identity.Owner.AccountId,f.Identity.Owner.VenueAccountId),new(WriterEnvelopeCodec.OperationWork));
                initial=RetentionSnapshotMaterializer.Decode(doc.RootElement,f.Identity.Owner,envelope.Work.Cumulative);
            }
            var context=new TrustedRetainContext(f.Identity.Owner,f.Principal,f.Deployment,f.Writer,f.Generation,f.Grant,17,command.OperationId,initial.Authority);
            start=RetentionAttemptStart.Create(context,Guid.NewGuid(),command.EvaluationUtc,encoded.Bytes,command,initial.Work,WriterEnvelopeCodec.OperationWork*3);
            await using(var charge=f.Command(service.Connection,tx,"SELECT created FROM tc_finance.charge_retention_attempt_v1(@u,@a,@v,@op,@start,@e,@deadline,@started,@codec,@attempt)"))
            {
                charge.Parameters.AddWithValue("op",command.OperationId);charge.Parameters.AddWithValue("start",start.Encode());charge.Parameters.AddWithValue("e",encoded.Bytes.ToArray());
                charge.Parameters["deadline"].Value=start.OriginalDeadlineUtc;charge.Parameters.AddWithValue("started",start.StartedUtc);
                charge.Parameters.AddWithValue("codec",start.CodecWork);charge.Parameters.AddWithValue("attempt",start.AttemptId);
                Assert.True((bool)(await charge.ExecuteScalarAsync())!);
            }
            await tx.CommitAsync();
        }
        if(priorReceipt)
        {
            await using var service=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
            await using var tx=await service.BeginSerializableAsync();
            var prepared=Assert.IsType<EntryLifecyclePlan>(EntryLifecyclePlan.Prepare(initial.Snapshot,command,initial.Work).Plan);
            Assert.True(prepared.IsValidFor(initial.Snapshot,out var work));Assert.True(work.TryDebit(new(StagePasses:1,CommitPasses:1),out var finalWork));
            var a=initial.Authority;var result=RetentionRecordCodec.EncodeResult(new(command.OperationId,1,prepared.Next.Version,prepared.Next.Head,
                a.DependencyVersion,a.DependencyHead,initial.Snapshot.Reservation.Remaining,finalWork));
            var args=new object[]{f.Identity.Owner.UserId,f.Identity.Owner.AccountId,f.Identity.Owner.VenueAccountId,command.OperationId,
                encoded.Bytes.ToArray(),start.Command.ToArray(),a.RecoveryVersion,a.AuthorizationVersion,a.AuthorizationHead,a.PermissionRevision,
                a.AccountVersion,a.AccountHead,a.WriterAuthorityVersion,f.Generation,f.Grant,new BigInteger(17),a.LifecycleVersion,a.LifecycleHead,
                a.ParentVersion,a.ParentHead,a.ReservationVersion,a.ReservationHead,a.DependencyVersion,a.DependencyHead,
                RetentionRecordCodec.EncodeState(prepared.Next),result,RetentionRecordCodec.EncodeWork(finalWork),1};
            await using var stage=new NpgsqlCommand("SELECT disposition FROM tc_finance.stage_retain_protection_v1("+string.Join(',',Enumerable.Range(0,args.Length).Select(i=>"@p"+i))+")",service.Connection,tx);
            for(var i=0;i<args.Length;i++)stage.Parameters.AddWithValue("p"+i,args[i]);
            Assert.Equal(1,await stage.ExecuteScalarAsync());await tx.CommitAsync();
        }
        await using(var service=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service")))
        {
            await using var tx=await service.BeginSerializableAsync();
            await using var observe=f.Command(service.Connection,tx,"SELECT tc_finance.observe_retention_admin_aware_v1(@u,@a,@v,@op,@e0,@start,@command,@e)::text");
            observe.Parameters.AddWithValue("op",command.OperationId);observe.Parameters.AddWithValue("start",start.Encode());observe.Parameters.AddWithValue("command",start.Command.ToArray());
            observe.Parameters.AddWithValue("e0",start.Envelope.ToArray());
            observe.Parameters.AddWithValue("e",RetentionOutcomeEvidence.Uncertain(start,Guid.NewGuid(),RetentionUncertainty.CommitAcknowledgementLost).Encode());
            using var observed=JsonDocument.Parse((string)(await observe.ExecuteScalarAsync())!);
            Assert.Equal(4,observed.RootElement.GetProperty("history").GetProperty("status").GetInt32());await tx.CommitAsync();
        }
        var admin=Guid.NewGuid();
        await using(var tx=await bootstrap.BeginTransactionAsync(IsolationLevel.Serializable))
        {
            await using var setup=f.Command(bootstrap,tx,"""
                INSERT INTO tc_finance."ServiceAccountBindings"("DatabaseLogin","UserId","AccountId","VenueAccountId","PrincipalId","DeploymentId","WriterId","Enabled")
                  VALUES('tradecore_financial_test_operator',@u,@a,@v,@admin,@deployment,@writer,true);
                INSERT INTO tc_finance."AuthorizationAuthorityHeads"("PrincipalKind","PrincipalId","ScopeKind","ScopeId","UserId","AccountId","VenueAccountId","Status","Version","Head","ExpiresUtc","PermissionRevision")
                  SELECT 2,@admin,2,"ScopeId","UserId","AccountId","VenueAccountId","Status","Version","Head","ExpiresUtc","PermissionRevision"
                  FROM tc_finance."AuthorizationAuthorityHeads" WHERE "PrincipalKind"=2 AND "PrincipalId"=@principal AND "AccountId"=@a;
                """);
            setup.Parameters.AddWithValue("admin",admin);await setup.ExecuteNonQueryAsync();await tx.CommitAsync();
        }
        var fixture=new OriginalFixture(f,start,admin);
        var filename=Path.Combine(EvidenceDirectory,"fixture-"+command.OperationId.ToString("N")+".json");
        await File.WriteAllTextAsync(filename,JsonSerializer.Serialize(new{operation=command.OperationId,owner=f.Identity.Owner,attempt=start.AttemptId,admin,priorReceipt,
            originalSha256=Convert.ToHexString(SHA256.HashData(start.Encode())),status="committed synthetic original; UNKNOWN/Held; not accepted"}));
        return fixture;
    }
}

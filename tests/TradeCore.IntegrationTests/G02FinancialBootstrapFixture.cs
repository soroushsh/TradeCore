using System.Collections.Immutable;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TradeCore.Application.FinancialArithmetic.Capacity;
using TradeCore.Application.FinancialArithmetic.Envelopes;
using TradeCore.Application.FinancialArithmetic.Reservations;
using TradeCore.Domain;
using TradeCore.Infrastructure.Persistence;
using TradeCore.Infrastructure.Persistence.G02;

namespace TradeCore.IntegrationTests;

// Original financial artifacts, unlike G02SchemaFixture's intentionally opaque rows.
// Privileged synthetic setup only. The caller owns a SERIALIZABLE transaction and
// rolls everything back; no committed fixture, deletion, migration or runtime grant.
internal sealed class G02FinancialBootstrapFixture
{
    internal required RetentionBootstrapCodec.Artifacts Artifacts { get; init; }
    internal required byte[] Bootstrap { get; set; }
    internal RetentionObligationCertificate? OriginalObligation { get; private set; }
    internal required EncodedWriterEnvelope Original { get; init; }
    internal Guid Deployment { get; } = Guid.NewGuid();
    internal Guid Generation { get; } = Guid.NewGuid();
    internal Guid Grant { get; } = Guid.NewGuid();
    internal Guid Writer { get; } = Guid.NewGuid();
    internal Guid Principal { get; } = Guid.NewGuid();
    internal Guid Domain { get; } = Guid.NewGuid();
    internal Guid[] Units { get; } = Enumerable.Range(0, 4).Select(_ => Guid.NewGuid()).ToArray();
    internal ReservationIdentity Identity => Artifacts.Admission.Request.Identity;

    internal EntryLifecycleCommand RetainCommand() => new(Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Artifacts.InitialCommand.Order,
        Artifacts.InitialState.Version,Artifacts.InitialState.Head,Artifacts.Dependencies.BoundaryUtc.AddMinutes(1),
        Dependency:new(Artifacts.Profile.Id,Artifacts.Dependencies));

    internal EncodedWriterEnvelope EnvelopeFor(EntryLifecycleCommand command)
    {
        var e=WriterEnvelopeCodec.Decode(Original.Bytes.AsSpan(),new(Identity.Owner.UserId,Identity.Owner.AccountId,Identity.Owner.VenueAccountId),new(WriterEnvelopeCodec.OperationWork));
        var s=new EntryLifecycleSnapshot(Identity.Owner,17,17,1,new(command.Order.Epoch.ProfileId,Artifacts.Profile.Version,Artifacts.Profile.Hash),
            Artifacts.Admission.Next,Artifacts.Admission,Artifacts.InitialState,null,Artifacts.Profile,Artifacts.Dependencies,3);
        var plan=Assert.IsType<EntryLifecyclePlan>(EntryLifecyclePlan.Prepare(s,command,Artifacts.Dependencies.CaptureWork).Plan);
        return WriterEnvelopeCodec.Encode(e with{Namespace="g02.retain-protection.v1",IdempotencyKey=command.OperationId.ToString("N"),
            ObservedUtc=command.EvaluationUtc,ExpectedVersions=[new(WriterVersionKind.Account,1),new(WriterVersionKind.Parent,1),
                new(WriterVersionKind.Order,command.ExpectedVersion),new(WriterVersionKind.Reservation,1)],
            Work=new(Artifacts.Dependencies.CaptureWork,plan.Dependency!.Work,plan.Dependency.Work)},new(WriterEnvelopeCodec.OperationWork));
    }

    internal static async Task<G02FinancialBootstrapFixture> Seed(NpgsqlConnection db, NpgsqlTransaction tx, bool wide = false, bool unknownDependencies = false, bool protectedObligation = false, bool linkedProtection = false, bool foreignProtection = false)
    {
        Assert.Equal(System.Data.IsolationLevel.Serializable, tx.IsolationLevel);
        await using(var identity = new NpgsqlCommand("SELECT current_database()='tradecore_paper_test' AND rolsuper FROM pg_catalog.pg_roles WHERE rolname=session_user", db, tx))
            Assert.True((bool)(await identity.ExecuteScalarAsync())!);
        var owner = new ReservationOwner(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var id = new ReservationIdentity(owner, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            new(Guid.NewGuid(), Guid.NewGuid()), ExposureDirection.Long, ReservationPositionMode.OneWay, null);
        var profile = new CapacityProfile("g02-original-"+Guid.NewGuid().ToString("N"), 1, 256, "synthetic-tests-v1",
            "Bounded synthetic original artifact fixture; no production calibration.",
            new(16384,8192,8192,16384,10_000_000,20_000_000,1_000_000_000_000,10_000_000,10_000_000,long.MaxValue,
                1_000_000,BigInteger.One<<240,BigInteger.One<<200,1_000_000,2,2,128,2_000_000));
        var epoch = new ReservationEpoch(Guid.NewGuid(), Guid.NewGuid(), profile.Version, profile.Hash);
        var origin = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
        var receipt = ValidatedEntryReceipt.Create(id, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, origin, new());
        var n = wide ? BigInteger.Pow(10,80) : BigInteger.One;
        var amounts = new ReservationAmounts(new(101*n),new(79*n),53*n,37*n);
        var admission = new ReservationStageReceipt(new(receipt.OriginOperationId,id,epoch,0,Guid.Empty,ReservationChangeKind.Admit,amounts),
            new(id,epoch,1,receipt.OriginOperationId,amounts,amounts,ReservationAmounts.Zero,ReservationAmounts.Zero));
        var order = new EntryOrderFacts(receipt,epoch,Guid.NewGuid(),Guid.NewGuid(),new(10));
        var initial = new EntryLifecycleCommand(Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),order,0,Guid.Empty,origin);
        var snapshot = new EntryLifecycleSnapshot(owner,17,17,1,new(epoch.ProfileId,1,profile.Hash),admission.Next,admission,null,null,profile);
        var plan = Assert.IsType<EntryLifecyclePlan>(EntryLifecyclePlan.Prepare(snapshot,initial).Plan);
        var facts = ProtectedDependencyFacts.Create(order,1,Guid.NewGuid(),true,origin.AddMinutes(1),profile.Limits.IntegerBits,
            [new("entry",order.OrderId,order.OrderGeneration,Guid.Empty,"entry-bucket",unknownDependencies?ProtectedDependencyState.Unknown:ProtectedDependencyState.Pending,
                amounts,1,origin,protectedObligation?ProtectedDependencyPurpose.Protection:ProtectedDependencyPurpose.EntryOrder)],[],[new("original","",1)],[]);
        var artifacts = new RetentionBootstrapCodec.Artifacts(profile,admission,initial,plan.Next,facts);
        var bootstrap = RetentionBootstrapCodec.Encode(artifacts);
        var envelope = new WriterEnvelope(new(owner.UserId,owner.AccountId,owner.VenueAccountId),"g02.synthetic-bootstrap.v1",receipt.OriginOperationId.ToString("N"),
            WriterEnvelopeAction.RetainProtection,new(id.Signal.SourceId,id.Signal.SignalId,null,order.OrderGeneration,null),
            new(id.ParentTradeId,id.StageId,null,1,null,epoch.EpochId),new(profile.Id,1,[..Convert.FromHexString(profile.Hash)]),
            [],[],origin,receipt.DeadlineUtc,"PDR-S1","PDR-W1",new(facts.CaptureWork,new(),facts.CaptureWork),
            [..ProtectedDependencyPersistenceCodec.Encode(facts)]);
        var encoded = WriterEnvelopeCodec.Encode(envelope,new(WriterEnvelopeCodec.OperationWork));
        var f = new G02FinancialBootstrapFixture{Artifacts=artifacts,Bootstrap=bootstrap,Original=encoded};
        if(protectedObligation)
        {
            f.OriginalObligation=new(owner,id.ReservationId,epoch.EpochId,facts.Version,facts.Head,"entry",Guid.NewGuid(),id.ParentTradeId,id.StageId,
                linkedProtection?Guid.NewGuid():null,linkedProtection?Guid.NewGuid():null,17,amounts,1,admission.Request.OperationId,admission.Request.OperationId,f.Generation,f.Grant);
            f.Bootstrap=RetentionBootstrapSealCodec.Encode(artifacts,[f.OriginalObligation]);
        }
        // EF supplies every historical public-column default explicitly. No production
        // service or risk preview is invoked; these rows provide owned FK provenance.
        await using(var path = new NpgsqlCommand("SET LOCAL search_path=public,pg_temp",db,tx)) await path.ExecuteNonQueryAsync();
        await using(var context = new TradeCoreDbContext(new DbContextOptionsBuilder<TradeCoreDbContext>().UseNpgsql(db).Options))
        {
            await context.Database.UseTransactionAsync(tx);
            var risk = Guid.NewGuid(); var decision = Guid.NewGuid();
            context.AddRange(new User{Id=owner.UserId,CreatedAtUtc=origin.UtcDateTime},
                new ExchangeAccount{Id=owner.VenueAccountId,UserId=owner.UserId,Name="synthetic",Exchange="Paper",CreatedAtUtc=origin.UtcDateTime},
                new PaperAccount{Id=owner.AccountId,UserId=owner.UserId},
                new RiskProfile{Id=risk,UserId=owner.UserId,Name="synthetic",CreatedAtUtc=origin.UtcDateTime},
                new RiskDecisionRecord{Id=decision,UserId=owner.UserId,RiskProfileId=risk,CreatedAtUtc=origin.UtcDateTime},
                new PaperOrder{Id=order.OrderId,UserId=owner.UserId,AccountId=owner.AccountId,ClientOrderId=order.OrderId.ToString("N"),
                    RequestHash=new string('0',64),Symbol="SYNTHETICUSDT",Side="Long",Kind="Limit",Status="Pending",Quantity=10,RiskDecisionId=decision});
            if(f.OriginalObligation is {PositionId:{} position,ProtectionId:{} protection})
            {
                PaperPosition Position(Guid key,Guid account)=>new(){Id=key,UserId=owner.UserId,AccountId=account,Symbol="SYNTHETICUSDT",Side="Long",
                    IsOpen=true,Quantity=1,QuantityStep=1,PriceTick=1,AverageEntryPrice=1,Leverage=1,Multiplier=1};
                context.Add(Position(position,owner.AccountId));
                var protectionAccount=owner.AccountId;var protectionPosition=position;
                if(foreignProtection)
                {
                    protectionAccount=Guid.NewGuid();protectionPosition=Guid.NewGuid();
                    context.AddRange(new PaperAccount{Id=protectionAccount,UserId=owner.UserId},Position(protectionPosition,protectionAccount));
                }
                context.Add(new PaperProtection{Id=protection,UserId=owner.UserId,AccountId=protectionAccount,PositionId=protectionPosition,Kind="StopLoss",Side="Sell",
                    Status="Active",TriggerPrice=1,Quantity=1,Sequence=1});
            }
            await context.SaveChangesAsync();
        }
        await using(var seed = f.Command(db,tx,"""
            SET LOCAL ROLE tradecore_paper_ledger_owner;
            INSERT INTO tc_finance."OwnedVenueBindings" ("UserId","AccountId","VenueAccountId") VALUES (@u,@a,@v);
            INSERT INTO tc_finance."CapacityProfileHistory" ("ProfileId","ProfileVersion","ProfileHash","TextualId","CanonicalBytes")
              VALUES (@profile,1,@hash,@profileId,@profileBytes);
            INSERT INTO tc_finance."AccountingDomains" ("DomainId","ProfileId","ProfileVersion","ProfileHash","Kind") VALUES (@domain,@profile,1,@hash,1);
            INSERT INTO tc_finance."RecoveryGenerations" ("DeploymentId","GenerationId","ExpectedReference","IsolationEvidence","AuthorizerId")
              VALUES (@deployment,@generation,@bootstrap,@bootstrap,@principal);
            INSERT INTO tc_finance."RecoveryAuthorityHead" ("DeploymentId","GenerationId","Held","Version") VALUES (@deployment,@generation,false,1);
            INSERT INTO tc_finance."ServiceAccountBindings" ("UserId","AccountId","VenueAccountId","DatabaseLogin","PrincipalId","DeploymentId","WriterId","Enabled")
              VALUES (@u,@a,@v,'tradecore_financial_test_service',@principal,@deployment,@writer,true);
            INSERT INTO tc_finance."AuthorizationAuthorityHeads" ("PrincipalKind","PrincipalId","ScopeKind","ScopeId","UserId","AccountId","VenueAccountId","Status","Version","Head","ExpiresUtc","PermissionRevision")
              VALUES (2,@principal,2,@a,@u,@a,@v,1,1,@admit,clock_timestamp()+interval '1 hour',@initial);
            INSERT INTO tc_finance."WriterGrants" ("UserId","AccountId","VenueAccountId","WriterGrantId","DeploymentId","GenerationId","Fence","WriterId","Cause")
              VALUES (@u,@a,@v,@grant,@deployment,@generation,17,@writer,'\x73796e746865746963');
            INSERT INTO tc_finance."WriterAuthorityHeads" ("UserId","AccountId","VenueAccountId","WriterGrantId","Version") VALUES (@u,@a,@v,@grant,1);
            INSERT INTO tc_finance."AccountAuthorityHeads" ("UserId","AccountId","VenueAccountId","Version","Head","ProducingOperation","GenerationId","WriterGrantId","Held","Cause")
              VALUES (@u,@a,@v,1,@initial,@initial,@generation,@grant,false,'\x73796e746865746963');
            INSERT INTO tc_finance."GlobalAuthorityHeads" ("AuthorityKind","AuthorityId","Version","Head","ProducingOperation","GenerationId","WriterGrantId","Held","Cause")
              VALUES (1,@deployment,1,@admit,@admit,@generation,@grant,false,'\x73796e746865746963');
            INSERT INTO tc_finance."UserAuthorityHeads" ("UserId","AuthorityKind","AuthorityId","Version","Head","ProducingOperation","GenerationId","WriterGrantId","Held","Cause")
              VALUES (@u,1,@u,1,@admit,@admit,@generation,@grant,false,'\x73796e746865746963');
            INSERT INTO tc_finance."ParentTradeIntents" ("UserId","AccountId","VenueAccountId","ParentId","SourceId","SignalId","InstrumentId","ConfigurationRevision","DomainId","Direction","Mode","InitialRisk","LifetimeGrantedRisk","Version","Head","ProducingOperation","GenerationId","WriterGrantId")
              VALUES (@u,@a,@v,@parent,@source,@signal,@instrument,@configuration,@domain,1,1,@risk,@risk,1,@admit,@admit,@generation,@grant);
            INSERT INTO tc_finance."EntryStages" ("UserId","AccountId","VenueAccountId","ParentId","StageId","Ordinal","AllocationRevision","FilledQuantity","PendingQuantity","PlannedQuantity","ValidatedReceipt","ReceivedUtc","DeadlineUtc","Version","Head","ProducingOperation","GenerationId","WriterGrantId")
              VALUES (@u,@a,@v,@parent,@stage,0,@initial,0,10,10,@admission,@received,@deadline,1,@initial,@initial,@generation,@grant);
            INSERT INTO tc_finance."Reservations" ("UserId","AccountId","VenueAccountId","ReservationId","ParentId","StageId","DomainId","Purpose","ActiveEpochId","Version","Head","ProducingOperation","GenerationId","WriterGrantId")
              VALUES (@u,@a,@v,@rid,@parent,@stage,@domain,1,@epoch,1,@admit,@admit,@generation,@grant);
            INSERT INTO tc_finance."ReservationEpochs" ("UserId","AccountId","VenueAccountId","ReservationId","EpochId","DomainId","ProfileId","ProfileVersion","ProfileHash","AdmissionOperationId","Certificate","OriginalEnvelope")
              VALUES (@u,@a,@v,@rid,@epoch,@domain,@profile,1,@hash,@admit,@bootstrap,@envelope);
            INSERT INTO tc_finance."DependencySnapshots" ("UserId","AccountId","VenueAccountId","ReservationId","DependencyVersion","EpochId","LifecycleHead","OperationId","Complete","BoundaryUtc","CanonicalBytes","Digest","NodeCount","EdgeCount","RecordCount","WorkBytes","DomainId")
              VALUES (@u,@a,@v,@rid,1,@epoch,@dependencyHead,@admit,true,@boundary,@dependency,pg_catalog.sha256(@dependency),1,0,1,@work,@domain);
            INSERT INTO tc_finance."EntryLifecycleHeads" ("UserId","AccountId","VenueAccountId","ReservationId","OrderId","OrderGeneration","Version","Head","GenerationId","WriterGrantId","CanonicalState","DependencyVersion","DependencyHead")
              VALUES (@u,@a,@v,@rid,@order,@orderGeneration,1,@initial,@generation,@grant,@state,1,@dependencyHead);
            """)) await seed.ExecuteNonQueryAsync();
        if(f.OriginalObligation is {} originalObligation)
        {
            await using var obligation=f.Command(db,tx,"""
                INSERT INTO tc_finance."ProtectedCloseObligations" ("UserId","AccountId","VenueAccountId","ObligationId","Certificate","DependencyId",
                  "EpochId","GenerationId","Head","ParentId","ProducingOperation","ReservationId","RetainedVector","StageId","Status","Version","WriterGrantId","PositionId","ProtectionId")
                VALUES (@u,@a,@v,@obligation,@certificate,convert_to('entry','UTF8'),@epoch,@generation,@admit,@parent,@admit,@rid,@retained,@stage,17,1,@grant,@position,@protection);
                """);
            obligation.Parameters.AddWithValue("certificate",RetentionRecordCodec.EncodeObligation(originalObligation));
            obligation.Parameters.AddWithValue("retained",RetentionRecordCodec.EncodeObligationVector(originalObligation.Retained));
            await obligation.ExecuteNonQueryAsync();
        }
        await using(var member=f.Command(db,tx,"""
            INSERT INTO tc_finance."DependencyMembers" ("UserId","AccountId","VenueAccountId","ReservationId","DependencyVersion","MemberId","OrderId","OrderGeneration","State","Purpose","CanonicalContent","ObligationId","PositionId","ProtectionId")
              VALUES (@u,@a,@v,@rid,1,'\x656e747279',@order,@orderGeneration,@dependencyState,@dependencyPurpose,@memberContent,@obligation,@position,@protection);
            """))await member.ExecuteNonQueryAsync();
        var values = new[]{amounts.Margin.Value,amounts.Risk.Value,amounts.Logical,amounts.ProtectedClose};
        for(var i=0;i<4;i++)
        {
            await using var dimension=f.Command(db,tx,"""
                INSERT INTO tc_finance."UnitDefinitions" ("UnitId","UnitVersion","Asset","Kind","Scale","QuantumNumerator","QuantumDenominator","Grammar")
                  VALUES (@unit,1,@asset,@kind,@scale,1,@quantum,'\x6730322d756e69742d7631');
                INSERT INTO tc_finance."DomainDimensions" ("DomainId","DimensionCode","UnitId","UnitVersion") VALUES (@domain,@dimension,@unit,1);
                INSERT INTO tc_finance."ReservationBalances" ("UserId","AccountId","VenueAccountId","ReservationId","EpochId","DomainId","DimensionCode","UnitId","UnitVersion","Granted","Remaining","Consumed","Released","Version","Head","ProducingOperation","GenerationId","WriterGrantId")
                  VALUES (@u,@a,@v,@rid,@epoch,@domain,@dimension,@unit,1,@amount,@amount,0,0,1,@admit,@admit,@generation,@grant);
                INSERT INTO tc_finance."DependencyBuckets" ("UserId","AccountId","VenueAccountId","ReservationId","DependencyVersion","BucketId","DimensionCode","DomainId","UnitId","UnitVersion","Amount")
                  VALUES (@u,@a,@v,@rid,1,'\x656e7472792d6275636b6574',@dimension,@domain,@unit,1,@amount);
                """);
            dimension.Parameters.AddWithValue("unit",f.Units[i]);dimension.Parameters.AddWithValue("dimension",i+1);
            dimension.Parameters.AddWithValue("asset",Encoding.UTF8.GetBytes(i<2?"USDT":profile.Id));dimension.Parameters.AddWithValue("kind",i<2?1:i);
            dimension.Parameters.AddWithValue("scale",i<2?112:0);dimension.Parameters.AddWithValue("quantum",i<2?BigInteger.Pow(10,112):BigInteger.One);
            dimension.Parameters.AddWithValue("amount",values[i]);await dimension.ExecuteNonQueryAsync();
        }
        await f.InsertOriginalOperation(db,tx,receipt.OriginOperationId,1,RetentionRecordCodec.EncodeAdmission(admission));
        await f.InsertOriginalOperation(db,tx,initial.OperationId,0,RetentionRecordCodec.EncodeState(plan.Next));
        await using(var final = f.Command(db,tx,"""
            INSERT INTO tc_finance."ReservationEvents" ("UserId","AccountId","VenueAccountId","ReservationId","EventVersion","EventId","EpochId","OperationId","EffectOrdinal","PreviousVersion","PreviousHead","Head","Grammar","CanonicalEvidence","DomainId")
              VALUES (@u,@a,@v,@rid,1,@admit,@epoch,@admit,0,0,@rid,@admit,'\x61646d69742d7631',@admission,@domain);
            INSERT INTO tc_finance."ReservationEventAmounts" ("UserId","AccountId","VenueAccountId","ReservationId","EventVersion","DomainId","DimensionCode","UnitId","UnitVersion","GrantedDelta","RemainingDelta","ConsumedDelta","ReleasedDelta")
              SELECT @u,@a,@v,@rid,1,@domain,"DimensionCode","UnitId","UnitVersion","Granted","Remaining",0,0 FROM tc_finance."ReservationBalances"
                WHERE "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v AND "ReservationId"=@rid;
            INSERT INTO tc_finance."OperationEffects" ("UserId","AccountId","VenueAccountId","OperationId","EffectOrdinal","Kind","ReservationId","EventVersion","BeforeHead","AfterHead")
              VALUES (@u,@a,@v,@admit,0,1,@rid,1,@rid,@admit);
            SET CONSTRAINTS ALL IMMEDIATE;
            SET CONSTRAINTS ALL DEFERRED;
            """))await final.ExecuteNonQueryAsync();
        return f;
    }

    private async Task InsertOriginalOperation(NpgsqlConnection db,NpgsqlTransaction tx,Guid operation,int effects,byte[] result)
    {
        await using var cmd=Command(db,tx,"""
            INSERT INTO tc_finance."FinancialOperationReceipts" ("UserId","AccountId","VenueAccountId","OperationId","Namespace","OriginalKey","Action","CanonicalBytes","Digest","Grammar","ResultBytes","ProfileId","ProfileVersion","ProfileHash","EffectCount")
              VALUES (@u,@a,@v,@op,convert_to('g02.synthetic-bootstrap.v1','UTF8'),@key,2,@envelope,@digest,'\x544357452d7631',@result,@profile,1,@hash,@effects);
            INSERT INTO tc_finance."OperationSeals" ("UserId","AccountId","VenueAccountId","OperationId","EffectCount","CanonicalWriteSet","Digest")
              VALUES (@u,@a,@v,@op,@effects,@bootstrap,pg_catalog.sha256(@bootstrap));
            INSERT INTO tc_finance."SecurityAuditEvents" ("AuditEventId","ActorKind","ActorId","UserId","AccountId","VenueAccountId","OperationId","Kind","Evidence","ObservedUtc")
              VALUES (@op,2,@principal,@u,@a,@v,@op,1,@bootstrap,@received);
            INSERT INTO tc_finance."FinancialOutbox" ("UserId","AccountId","VenueAccountId","MessageId","OperationId","EventKind","EventOrdinal","Payload")
              VALUES (@u,@a,@v,@op,@op,1,0,@result);
            """);
        cmd.Parameters.AddWithValue("op",operation);cmd.Parameters.AddWithValue("effects",effects);cmd.Parameters.AddWithValue("result",result);
        // A distinct canonical outer key for each original operation.
        var e=WriterEnvelopeCodec.Decode(Original.Bytes.AsSpan(),new(Identity.Owner.UserId,Identity.Owner.AccountId,Identity.Owner.VenueAccountId),new(WriterEnvelopeCodec.OperationWork));
        var original=WriterEnvelopeCodec.Encode(e with{IdempotencyKey=operation.ToString("N")},new(WriterEnvelopeCodec.OperationWork));
        cmd.Parameters["envelope"].Value=original.Bytes.ToArray();cmd.Parameters.AddWithValue("key",Encoding.UTF8.GetBytes(operation.ToString("N")));
        cmd.Parameters.AddWithValue("digest",Convert.FromHexString(original.Digest));await cmd.ExecuteNonQueryAsync();
    }

    internal NpgsqlCommand Command(NpgsqlConnection db,NpgsqlTransaction tx,string sql)
    {
        var a=Artifacts;var order=a.InitialCommand.Order;var id=Identity;var owner=id.Owner;
        var cmd=new NpgsqlCommand(sql,db,tx){CommandTimeout=15};
        foreach(var (name,value) in new (string,object)[]{("u",owner.UserId),("a",owner.AccountId),("v",owner.VenueAccountId),
            ("profile",order.Epoch.ProfileId),("hash",Convert.FromHexString(a.Profile.Hash)),("profileId",Encoding.UTF8.GetBytes(a.Profile.Id)),
            ("profileBytes",RetentionRecordCodec.EncodeProfile(a.Profile)),("domain",Domain),("deployment",Deployment),("generation",Generation),
            ("grant",Grant),("writer",Writer),("principal",Principal),("admit",a.Admission.Request.OperationId),("initial",a.InitialCommand.OperationId),
            ("parent",id.ParentTradeId),("stage",id.StageId),("rid",id.ReservationId),("epoch",order.Epoch.EpochId),
            ("source",id.Signal.SourceId),("signal",id.Signal.SignalId),("instrument",id.InstrumentId),("configuration",order.Receipt.ConfigurationRevision),
            ("risk",a.Admission.Next.Granted.Risk.Value),("admission",RetentionRecordCodec.EncodeAdmission(a.Admission)),
            ("received",order.Receipt.ReceivedUtc),("deadline",order.Receipt.DeadlineUtc),("boundary",a.Dependencies.BoundaryUtc),
            ("dependency",ProtectedDependencyPersistenceCodec.Encode(a.Dependencies)),("dependencyHead",a.Dependencies.Head),
            ("dependencyState",(int)a.Dependencies.Nodes[0].State),
            ("dependencyPurpose",(int)a.Dependencies.Nodes[0].Purpose),("memberContent",OriginalObligation is null?ProtectedDependencyPersistenceCodec.Encode(a.Dependencies):Bootstrap),
            ("work",RetentionRecordCodec.EncodeWork(a.Dependencies.CaptureWork)),("state",RetentionRecordCodec.EncodeState(a.InitialState)),
            ("order",order.OrderId),("orderGeneration",order.OrderGeneration),("bootstrap",Bootstrap),("envelope",Original.Bytes.ToArray())})
            cmd.Parameters.AddWithValue(name,value);
        cmd.Parameters.AddWithValue("obligation",NpgsqlTypes.NpgsqlDbType.Uuid,(object?)OriginalObligation?.ObligationId??DBNull.Value);
        cmd.Parameters.AddWithValue("position",NpgsqlTypes.NpgsqlDbType.Uuid,(object?)OriginalObligation?.PositionId??DBNull.Value);
        cmd.Parameters.AddWithValue("protection",NpgsqlTypes.NpgsqlDbType.Uuid,(object?)OriginalObligation?.ProtectionId??DBNull.Value);
        return cmd;
    }
}

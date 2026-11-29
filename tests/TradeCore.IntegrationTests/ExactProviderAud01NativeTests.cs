using System.Data;
using System.Data.Common;
using System.Diagnostics;
using System.Numerics;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;
using NpgsqlTypes;
using TradeCore.Application.FinancialArithmetic.Capacity;
using TradeCore.Infrastructure.Persistence.ExactNumerics;
using TradeCore.ProviderTests;
using Xunit.Abstractions;
using static TradeCore.IntegrationTests.ExactProviderAcceptanceSupport;

namespace TradeCore.IntegrationTests;

#pragma warning disable EF1003 // SQL predicates come exclusively from the closed test-only switch below; values remain parameters.

// Authored by Codex /root for the post-AUD-01 native validation assignment,
// attachment bdeab1dd-f63a-4f0c-b3b3-ec766dacf08c. Not an independent acceptance.
public sealed class ExactProviderAud01NativeTests(ITestOutputHelper output)
{
    [Fact]
    public async Task GuardedEnvironmentRecordsReadOnlyIdentityVersionsAndOptionalCapability()
    {
        await using var c=await Open();
        await using var tx=await c.BeginTransactionAsync();
        await using var command=new NpgsqlCommand("""
            SELECT current_database(),session_user,current_user,current_schema(),current_setting('search_path'),
              current_setting('default_transaction_read_only'),current_setting('transaction_read_only'),
              current_setting('server_encoding'),current_setting('client_encoding'),current_setting('server_version'),
              (SELECT count(*) FROM pg_catalog.pg_extension WHERE extname='citext'),
              (SELECT count(*) FROM pg_catalog.pg_type WHERE typname='citext'),
              EXISTS (SELECT 1 FROM pg_catalog.pg_type t
                JOIN pg_catalog.pg_namespace n ON n.oid=t.typnamespace
                JOIN pg_catalog.pg_depend d ON d.classid='pg_catalog.pg_type'::regclass AND d.objid=t.oid
                  AND d.refclassid='pg_catalog.pg_extension'::regclass AND d.deptype='e'
                JOIN pg_catalog.pg_extension e ON e.oid=d.refobjid
                WHERE n.nspname='public' AND t.typname='citext' AND t.typtype='b' AND e.extname='citext'
                  AND t.typinput='pg_catalog.textin'::regproc AND t.typoutput='pg_catalog.textout'::regproc
                  AND t.typreceive='pg_catalog.textrecv'::regproc AND t.typsend='pg_catalog.textsend'::regproc)
            """,c,tx);
        await using var r=await command.ExecuteReaderAsync();Assert.True(await r.ReadAsync());
        Assert.Equal(PaperTestConnection.ExpectedDatabase,r.GetString(0));
        Assert.Equal(PaperTestConnection.ExpectedRunner,r.GetString(1));Assert.Equal(r.GetString(1),r.GetString(2));
        Assert.Equal("public",r.GetString(3));Assert.Equal("public,pg_temp",r.GetString(4).Replace(" ",""));
        Assert.Equal("on",r.GetString(5));Assert.Equal("on",r.GetString(6));
        Assert.Equal("UTF8",r.GetString(7));Assert.Equal("UTF8",r.GetString(8));
        output.WriteLine(System.Text.Json.JsonSerializer.Serialize(new {
            Host=c.Host,Port=c.Port,Database=r.GetString(0),SessionUser=r.GetString(1),EffectiveUser=r.GetString(2),
            Schema=r.GetString(3),SearchPath=r.GetString(4),DefaultReadOnly=r.GetString(5),TransactionReadOnly=r.GetString(6),
            ServerEncoding=r.GetString(7),ClientEncoding=r.GetString(8),PostgreSql=r.GetString(9),
            CitextExtensions=r.GetInt64(10),CitextTypes=r.GetInt64(11),CitextQualified=r.GetBoolean(12),
            Npgsql=typeof(NpgsqlConnection).Assembly.GetName().Version?.ToString(),
            EfCore=typeof(DbContext).Assembly.GetName().Version?.ToString(),
            NpgsqlEf=typeof(Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure.NpgsqlDbContextOptionsBuilder).Assembly.GetName().Version?.ToString(),
            StrictPrivilegeGuard="PASS: unchanged PaperTestConnection.OpenVerifiedAsync"}));
    }

    [Theory]
    [InlineData("numeric")] [InlineData("generic-numeric")] [InlineData("inferred-numeric")]
    [InlineData("array")] [InlineData("generic-array")] [InlineData("nullable-array")]
    [InlineData("list")] [InlineData("generic-list")] [InlineData("nullable-list")]
    [InlineData("inferred-array")] [InlineData("empty-array")]
    [InlineData("text")] [InlineData("generic-text")] [InlineData("inferred-text")]
    [InlineData("varchar")] [InlineData("bpchar")] [InlineData("name")] [InlineData("empty-text")]
    [InlineData("bool")] [InlineData("short")] [InlineData("byte")] [InlineData("int")]
    [InlineData("inferred-int")] [InlineData("long")] [InlineData("guid")]
    [InlineData("timestamp")] [InlineData("utc")] [InlineData("offset")]
    [InlineData("dbtype-int")] [InlineData("catalog-numeric")] [InlineData("catalog-text")]
    [InlineData("numeric-null")] [InlineData("generic-null")] [InlineData("array-null")]
    [InlineData("text-null")] [InlineData("untyped-dbnull")]
    public async Task SupportedParametersBindThroughEfAndPinAdmittedTypes(string shape)
    {
        var p=Policy(); using var op=ExactProviderFixture.Operation(p);
        await using var c=await Open();
        var (parameter,type,predicate)=Supported(shape);
        var observer=new Observer();
        await using var db=Database(c,p,observer);
        using var activity=new NativeActivities();
        var before=op.Budget.Usage;
        Assert.True(await db.Database.SqlQueryRaw<bool>("SELECT "+predicate+" AS \"Value\"",parameter).SingleAsync());
        Assert.Equal(1,observer.Entering); Assert.Equal(1,observer.Executed);
        Assert.True(activity.Started>0,"Successful EF SELECT must prove native activity instrumentation is active.");
        var executed=Assert.IsAssignableFrom<NpgsqlParameter>(Assert.Single(observer.Parameters));
        Assert.Equal(type,executed.NpgsqlDbType);
        if(executed.Value is not (null or DBNull))
            Assert.Equal(type,typeof(NpgsqlParameter).GetField("_npgsqlDbType",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(executed));
        Assert.True(op.Budget.Usage.Operations>before.Operations);
        output.WriteLine("shape={0}; nativeActivities={1}; enum={2}; callerCloned={3}; usage={4}",shape,activity.Started,executed.NpgsqlDbType,!ReferenceEquals(parameter,executed),op.Budget.Usage);
    }

    private static (NpgsqlParameter,NpgsqlDbType,string) Supported(string shape)
    {
        var numeric=NpgsqlDbType.Numeric; var array=numeric|NpgsqlDbType.Array;
        var values=new BigInteger[]{1,-3};
        return shape switch
        {
            "numeric" => (P(numeric,new BigInteger(7)),numeric,"{0}::numeric = 7"),
            "generic-numeric" => (new NpgsqlParameter<BigInteger>("v",7){NpgsqlDbType=numeric},numeric,"{0}::numeric = 7"),
            "inferred-numeric" => (new("v",new BigInteger(7)),numeric,"{0}::numeric = 7"),
            "array" => (P(array,values),array,"{0}::numeric[] = ARRAY[1,-3]::numeric[]"),
            "generic-array" => (new NpgsqlParameter<BigInteger[]>("v",values){NpgsqlDbType=array},array,"{0}::numeric[] = ARRAY[1,-3]::numeric[]"),
            "nullable-array" => (P(array,new BigInteger?[]{1,null}),array,"{0}::numeric[] = ARRAY[1,NULL]::numeric[]"),
            "list" => (P(array,values.ToList()),array,"{0}::numeric[] = ARRAY[1,-3]::numeric[]"),
            "generic-list" => (new NpgsqlParameter<List<BigInteger>>("v",values.ToList()){NpgsqlDbType=array},array,"{0}::numeric[] = ARRAY[1,-3]::numeric[]"),
            "nullable-list" => (P(array,new List<BigInteger?>{1,null}),array,"{0}::numeric[] = ARRAY[1,NULL]::numeric[]"),
            "inferred-array" => (new("v",values),array,"{0}::numeric[] = ARRAY[1,-3]::numeric[]"),
            "empty-array" => (P(array,Array.Empty<BigInteger>()),array,"cardinality({0}::numeric[]) = 0"),
            "text" => (P(NpgsqlDbType.Text,"éفارسی🙂"),NpgsqlDbType.Text,"{0}::text = 'éفارسی🙂'"),
            "generic-text" => (new NpgsqlParameter<string>("v","é🙂"){NpgsqlDbType=NpgsqlDbType.Text},NpgsqlDbType.Text,"{0}::text = 'é🙂'"),
            "inferred-text" => (new("v","é🙂"),NpgsqlDbType.Text,"{0}::text = 'é🙂'"),
            "varchar" => (P(NpgsqlDbType.Varchar,"é🙂"),NpgsqlDbType.Varchar,"{0}::text = 'é🙂'"),
            "bpchar" => (P(NpgsqlDbType.Char,"é🙂"),NpgsqlDbType.Char,"{0}::text = 'é🙂'"),
            "name" => (P(NpgsqlDbType.Name,"é"),NpgsqlDbType.Name,"{0}::text = 'é'"),
            "empty-text" => (P(NpgsqlDbType.Text,""),NpgsqlDbType.Text,"{0}::text = ''"),
            "bool" => (P(NpgsqlDbType.Boolean,true),NpgsqlDbType.Boolean,"{0}::boolean"),
            "short" => (P(NpgsqlDbType.Smallint,(short)7),NpgsqlDbType.Smallint,"{0}::smallint = 7"),
            "byte" => (P(NpgsqlDbType.Smallint,(byte)7),NpgsqlDbType.Smallint,"{0}::smallint = 7"),
            "int" => (P(NpgsqlDbType.Integer,7),NpgsqlDbType.Integer,"{0}::integer = 7"),
            "inferred-int" => (new("v",7),NpgsqlDbType.Integer,"{0}::integer = 7"),
            "long" => (P(NpgsqlDbType.Bigint,7L),NpgsqlDbType.Bigint,"{0}::bigint = 7"),
            "guid" => (P(NpgsqlDbType.Uuid,Guid.Empty),NpgsqlDbType.Uuid,"{0}::uuid = '00000000-0000-0000-0000-000000000000'::uuid"),
            "timestamp" => (P(NpgsqlDbType.Timestamp,DateTime.SpecifyKind(DateTime.UnixEpoch,DateTimeKind.Unspecified)),NpgsqlDbType.Timestamp,"{0}::timestamp = '1970-01-01'::timestamp"),
            "utc" => (P(NpgsqlDbType.TimestampTz,DateTime.UnixEpoch),NpgsqlDbType.TimestampTz,"{0}::timestamptz = '1970-01-01 00:00:00+00'::timestamptz"),
            "offset" => (P(NpgsqlDbType.TimestampTz,DateTimeOffset.UnixEpoch),NpgsqlDbType.TimestampTz,"{0}::timestamptz = '1970-01-01 00:00:00+00'::timestamptz"),
            "dbtype-int" => (new("v",7){DbType=DbType.Int32},NpgsqlDbType.Integer,"{0}::integer = 7"),
            "catalog-numeric" => (new("v",new BigInteger(7)){DataTypeName="pg_catalog.numeric"},numeric,"{0}::numeric = 7"),
            "catalog-text" => (new("v","é"){DataTypeName="pg_catalog.text"},NpgsqlDbType.Text,"{0}::text = 'é'"),
            "numeric-null" => (P(numeric,DBNull.Value),numeric,"{0}::numeric IS NULL"),
            "generic-null" => (new NpgsqlParameter<BigInteger?>("v",null){NpgsqlDbType=numeric},numeric,"{0}::numeric IS NULL"),
            "array-null" => (P(array,DBNull.Value),array,"{0}::numeric[] IS NULL"),
            "text-null" => (P(NpgsqlDbType.Text,DBNull.Value),NpgsqlDbType.Text,"{0}::text IS NULL"),
            "untyped-dbnull" => (new("v",DBNull.Value),NpgsqlDbType.Unknown,"{0}::numeric IS NULL"),
            _ => throw new ArgumentOutOfRangeException(nameof(shape))
        };
    }

    [Theory]
    [InlineData("bytea")] [InlineData("generic-bytea")] [InlineData("inferred-bytea")]
    [InlineData("integer-array")] [InlineData("json")] [InlineData("jsonb")]
    [InlineData("composite")] [InlineData("range")] [InlineData("multirange")]
    [InlineData("stream")] [InlineData("unknown")] [InlineData("numeric-string")]
    [InlineData("text-integer")] [InlineData("output")] [InlineData("input-output")]
    [InlineData("return-value")] [InlineData("conflicting-metadata")]
    public async Task UnsupportedParametersStopAtProductionInterceptorBeforeNativeActivity(string shape)
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);await using var c=await Open();
        using var stream=new UnreadStream();
        var parameter=shape switch
        {
            "bytea"=>P(NpgsqlDbType.Bytea,new byte[32]),
            "generic-bytea"=>new NpgsqlParameter<byte[]>("v",new byte[32]){NpgsqlDbType=NpgsqlDbType.Bytea},
            "inferred-bytea"=>new("v",new byte[32]),
            "integer-array"=>P(NpgsqlDbType.Array|NpgsqlDbType.Integer,new[]{1}),
            "json"=>P(NpgsqlDbType.Json,"{}"), "jsonb"=>P(NpgsqlDbType.Jsonb,"{}"),
            "composite"=>new("v",new {N=1}){DataTypeName="public.aud01_pair"},
            "range"=>P(NpgsqlDbType.Range|NpgsqlDbType.Numeric,new NpgsqlRange<BigInteger>(1,2)),
            "multirange"=>P(NpgsqlDbType.Multirange|NpgsqlDbType.Numeric,new[]{new NpgsqlRange<BigInteger>(1,2)}),
            "stream"=>P(NpgsqlDbType.Bytea,stream), "unknown"=>P(NpgsqlDbType.Unknown,"1"),
            "numeric-string"=>P(NpgsqlDbType.Numeric,"1"), "text-integer"=>P(NpgsqlDbType.Text,BigInteger.One),
            "output"=>new("v",NpgsqlDbType.Text){Value="1",Direction=ParameterDirection.Output},
            "input-output"=>new("v",NpgsqlDbType.Text){Value="1",Direction=ParameterDirection.InputOutput},
            "return-value"=>new("v",NpgsqlDbType.Text){Value="1",Direction=ParameterDirection.ReturnValue},
            "conflicting-metadata"=>new("v",BigInteger.One){NpgsqlDbType=NpgsqlDbType.Numeric,DataTypeName="bytea"},
            _=>throw new ArgumentOutOfRangeException(nameof(shape))
        };
        var observer=new Observer();await using var db=Database(c,p,observer);
        using var activity=new NativeActivities();var before=op.Budget.Usage;
        var error=await Assert.ThrowsAsync<NotSupportedException>(()=>db.Database.SqlQueryRaw<bool>("SELECT {0} IS NULL AS \"Value\"",parameter).SingleAsync());
        Assert.Equal(1,observer.Entering);Assert.Equal(0,observer.Executed);
        Assert.Contains("Exact provider",error.Message,StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0,activity.Started);Assert.Equal(0,stream.Reads);
        Assert.True(op.Budget.Usage.Operations>before.Operations);
        Assert.True(op.Budget.Usage.InputBytes>before.InputBytes);
        output.WriteLine("shape={0}; productionEntered={1}; nativeActivities={2}; streamReads={3}; usage={4}",shape,observer.Entering,activity.Started,stream.Reads,op.Budget.Usage);
    }

    [Theory] [InlineData(-1)] [InlineData(0)] [InlineData(1)]
    public async Task RepeatedTextParametersUseOneCumulativeQuotaBeforeNativeExecution(int spare)
    {
        const string sql="SELECT ({0}::text = 'é' AND {1}::text = 'é' AND {0}::text = {1}::text) AS \"Value\"";
        long required;
        var p=Policy();
        using(var measure=ExactProviderFixture.Operation(p))
        {
            await using var c=await Open();var observer=new Observer();await using var db=Database(c,p,observer);
            var before=measure.Budget.Usage.InputBytes;
            Assert.True(await db.Database.SqlQueryRaw<bool>(sql,P(NpgsqlDbType.Text,"é"),new NpgsqlParameter("w",NpgsqlDbType.Text){Value="é"}).SingleAsync());
            required=measure.Budget.Usage.InputBytes-before;
            Assert.Equal(2,observer.ParameterCount);
        }
        using var op=ExactProviderFixture.Operation(p);await using var connection=await Open();var observation=new Observer();
        await using var database=Database(connection,p,observation);
        op.Budget.ChargeResources(Zero with{InputBytes=p.Profile.Limits.InputBytes-required-spare});
        using var activity=new NativeActivities();
        var query=database.Database.SqlQueryRaw<bool>(sql,P(NpgsqlDbType.Text,"é"),new NpgsqlParameter("w",NpgsqlDbType.Text){Value="é"});
        if(spare<0){Assert.Equal("input-bytes",(await Assert.ThrowsAsync<CapacityExceededException>(()=>query.SingleAsync())).Resource);Assert.Equal(0,activity.Started);Assert.Equal(0,observation.Executed);}
        else {Assert.True(await query.SingleAsync());Assert.True(activity.Started>0);Assert.Equal(p.Profile.Limits.InputBytes-spare,op.Budget.Usage.InputBytes);}
        Assert.Equal(1,observation.Entering);
        output.WriteLine("spare={0}; required={1}; nativeActivities={2}; usage={3}",spare,required,activity.Started,op.Budget.Usage);
    }

    private static NpgsqlParameter P(NpgsqlDbType type,object value)=>new("v",type){Value=value};
    private static ExactProbeContext Database(NpgsqlConnection c,ExactNumericPolicy p,Observer observer)
        =>new(new DbContextOptionsBuilder().UseNpgsql(c).AddInterceptors(observer).Options,p);
    private sealed class Observer:DbCommandInterceptor
    {
        internal int Entering,Executed,ParameterCount;
        internal DbParameter[] Parameters=[];
        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,CommandEventData eventData,InterceptionResult<DbDataReader> result,CancellationToken cancellationToken=default)
        {Entering++;ParameterCount=command.Parameters.Count;Parameters=command.Parameters.Cast<DbParameter>().ToArray();return new(result);}
        public override ValueTask<DbDataReader> ReaderExecutedAsync(DbCommand command,CommandExecutedEventData eventData,DbDataReader result,CancellationToken cancellationToken=default)
        {Executed++;return new(result);}
    }
    private sealed class NativeActivities:IDisposable
    {
        private readonly ActivityListener listener;
        private int started;
        internal int Started=>Volatile.Read(ref started);
        internal NativeActivities()
        {
            listener=new ActivityListener{ShouldListenTo=s=>s.Name=="Npgsql",Sample=(ref ActivityCreationOptions<ActivityContext> _)=>ActivitySamplingResult.AllData,
                SampleUsingParentId=(ref ActivityCreationOptions<string> _)=>ActivitySamplingResult.AllData,ActivityStarted=_=>Interlocked.Increment(ref started)};
            ActivitySource.AddActivityListener(listener);
        }
        public void Dispose()=>listener.Dispose();
    }
    private sealed class UnreadStream:MemoryStream
    {
        internal int Reads;
        public override int Read(byte[] buffer,int offset,int count){Reads++;throw new InvalidOperationException("Excluded stream consumed");}
        public override int Read(Span<byte> buffer){Reads++;throw new InvalidOperationException("Excluded stream consumed");}
    }
}

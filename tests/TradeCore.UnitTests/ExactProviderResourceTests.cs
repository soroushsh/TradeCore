using System.Collections;
using System.Data;
using System.Data.Common;
using System.Numerics;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using TradeCore.Application.FinancialArithmetic;
using TradeCore.Application.FinancialArithmetic.Capacity;
using TradeCore.Infrastructure.Persistence.ExactNumerics;
using TradeCore.ProviderTests;
using Xunit.Abstractions;

namespace TradeCore.UnitTests;

public sealed class ExactProviderResourceTests(ITestOutputHelper output)
{
    private static ExactNumericPolicy Policy(CapacityLimits? limits=null,int version=1)
        => new(new CapacityProfile("provider-resource-tests",version,256,"test-only","No production defaults.",
            limits??ExactProviderFixture.Policy().Profile.Limits));

    [Theory]
    [MemberData(nameof(ExactProviderRegressionVectors.Divisions),MemberType=typeof(ExactProviderRegressionVectors))]
    public void ClrSignedDivisionOracleConservesQuotientAndRemainder(BigInteger n,BigInteger d)
    {
        var q=n/d; var r=n%d;
        Assert.Equal(n,q*d+r); Assert.True(BigInteger.Abs(r)<BigInteger.Abs(d));
        Assert.True(r.IsZero || r.Sign==n.Sign);
        Assert.Equal(q,ExactInteger.FloorDivide(n,d)+(n.Sign*d.Sign<0 && !r.IsZero ? 1 : 0));
    }

    [Theory] [InlineData("validate")] [InlineData("numerator")] [InlineData("denominator")]
    [InlineData("format")] [InlineData("parse")] [InlineData("ratio")] [InlineData("factory")] [InlineData("parameter")]
    public void EveryPublicConversionFailsWithoutAnExplicitArena(string path)
    {
        var p=Policy();
        Assert.Throws<InvalidOperationException>(()=> {
            switch(path) {
                case "validate":p.Validate(1);break; case "numerator":p.ValidateNumerator(1);break;
                case "denominator":p.ValidateDenominator(1);break; case "format":p.FormatComponent(1);break;
                case "parse":p.ParseComponent("1");break; case "ratio":p.ReadRational(1,3);break;
                case "factory":ExactRationalComponents.From(new Rational(1,3),p);break;
                default:
                    using(var db=new ExactProbeContext(new DbContextOptionsBuilder().UseNpgsql((string?)null).Options,p))
                    using(var command=new NpgsqlCommand())
                        db.Model.FindEntityType(typeof(ExactProbeRow))!.FindProperty("Money")!.GetRelationalTypeMapping()
                            .CreateParameter(command,"money",new MoneyUnits(1));
                    break;
            }
        });
    }

    [Theory] [InlineData("format")] [InlineData("parse")]
    public void Audited19729ByteCounterexampleRejectsBeforeExpensiveAllocation(string mode)
    {
        var p=Policy(ExactProviderFixture.Policy().Profile.Limits with { InputBytes=2000,OutputBytes=10000,EstimatedBytes=8_000_000 });
        using var operation=ExactProviderFixture.Operation(p);
        var n=(BigInteger.One<<65536)-1;
        var text=CanonicalInteger.Format(n); // trusted test operand prepared outside measured boundary
        var before=GC.GetAllocatedBytesForCurrentThread();
        var error=Assert.Throws<CapacityExceededException>(()=> { if(mode=="format")p.FormatComponent(n); else p.ParseComponent(text); });
        var allocated=GC.GetAllocatedBytesForCurrentThread()-before;
        Assert.Equal(mode=="format"?"output-bytes":"input-bytes",error.Resource);
        Assert.InRange(allocated,0,16384);
        output.WriteLine($"Before: accepted {text.Length} bytes; after: {error.Resource}, measuredThreadBytes={allocated}.");
    }

    [Theory] [InlineData(-1)] [InlineData(0)] [InlineData(1)]
    public void CumulativeInputAndOutputHaveExactBoundaries(int offset)
    {
        var p=Policy(ExactProviderFixture.Policy().Profile.Limits with { InputBytes=2000,OutputBytes=10000 });
        var budget=new CapacityOperationBudget(p.Profile);
        // Existing usage is preserved when a provider operation joins the same arena.
        budget.ChargeResources(new(0,0,0,0,0,0,1998,9998));
        using var operation=p.BeginOperation(budget);
        var text=offset<0?"1":offset==0?"12":"123";
        if(offset>0)
        {
            Assert.Throws<CapacityExceededException>(()=>p.ParseComponent(text));
            Assert.Throws<CapacityExceededException>(()=>p.FormatComponent(123));
        }
        else
        {
            Assert.Equal(BigInteger.Parse(text),p.ParseComponent(text));
            Assert.Equal(text,p.FormatComponent(BigInteger.Parse(text)));
            Assert.Equal(2000+offset,budget.Usage.InputBytes); Assert.Equal(10000+offset,budget.Usage.OutputBytes);
        }
        Assert.True(budget.Usage.InputBytes<=p.Profile.Limits.InputBytes);
        Assert.True(budget.Usage.OutputBytes<=p.Profile.Limits.OutputBytes);
    }

    [Theory] [InlineData(-1)] [InlineData(0)] [InlineData(1)]
    public void ModeledByteBudgetBoundaryRejectsBeforeComponentInspection(int offset)
    {
        var p=Policy(); long cost;
        using(var measure=ExactProviderFixture.Operation(p))
        { var before=measure.Budget.Usage.EstimatedBytes; p.Validate(BigInteger.One<<512); cost=measure.Budget.Usage.EstimatedBytes-before; }
        var budget=new CapacityOperationBudget(p.Profile);
        using var operation=p.BeginOperation(budget);
        budget.ChargeInfrastructure(p.Profile.Limits.EstimatedBytes-budget.Usage.EstimatedBytes-cost+offset,0);
        if(offset>0)Assert.Throws<CapacityExceededException>(()=>p.Validate(BigInteger.One<<512));
        else Assert.Equal(BigInteger.One<<512,p.Validate(BigInteger.One<<512));
        Assert.True(budget.Usage.EstimatedBytes<=p.Profile.Limits.EstimatedBytes);
    }

    [Theory] [InlineData("work")] [InlineData("operations")] [InlineData("gcd")]
    public void SharedBudgetsCannotBeResetByLaterConversions(string limit)
    {
        var p=Policy(ExactProviderFixture.Policy().Profile.Limits with {AllocationSteps=20_000_000}); var budget=new CapacityOperationBudget(p.Profile);
        using var operation=p.BeginOperation(budget);
        var remaining=limit switch {
            "work"=>new ResourceRequirements(0,0,0,0,0,p.Profile.Limits.WorkUnits-budget.Usage.WorkUnits,0,0),
            "operations"=>new(0,0,p.Profile.Limits.Operations-budget.Usage.Operations,0,0,0,0,0),
            _=>new(0,0,0,p.Profile.Limits.GcdSteps,0,0,0,0)
        };
        budget.ChargeResources(remaining);
        Assert.Throws<CapacityExceededException>(()=> { if(limit=="gcd")p.ReadRational(1,3);else p.Validate(1); });
        Assert.True(budget.Usage.WorkUnits<=p.Profile.Limits.WorkUnits);
        Assert.True(budget.Usage.Operations<=p.Profile.Limits.Operations);
        Assert.True(budget.Usage.GcdSteps<=p.Profile.Limits.GcdSteps);
    }

    [Fact]
    public void AdversarialGcdIsPrepaidBeforeItsLocalTraceOrRemainders()
    {
        var p=Policy(ExactProviderFixture.Policy().Profile.Limits with {EstimatedBytes=8_000_000});
        var a=BigInteger.One;var b=BigInteger.One;
        while(b.GetBitLength()<4096)(a,b)=(b,a+b);
        using var operation=ExactProviderFixture.Operation(p);
        var before=GC.GetAllocatedBytesForCurrentThread();
        Assert.Throws<CapacityExceededException>(()=>p.ReadRational(a,b));
        var allocated=GC.GetAllocatedBytesForCurrentThread()-before;
        Assert.InRange(allocated,0,16384); Assert.Equal(0,operation.Budget.Usage.GcdSteps);
        output.WriteLine($"4096-bit Fibonacci normalization rejected before execution; allocation={allocated}.");
    }

    [Fact]
    public async Task SharedWorkerChargesAreAtomicAndRetainThePinnedProfile()
    {
        var p=Policy(); var next=Policy(version:2); var budget=new CapacityOperationBudget(p.Profile);
        Assert.Throws<InvalidOperationException>(()=>next.BeginOperation(budget));
        using var operation=p.BeginOperation(budget);
        var start=budget.Usage;
        await Task.WhenAll(Task.Run(()=>{for(var i=0;i<100;i++)p.Validate(1);}),
            Task.Run(()=>{for(var i=0;i<100;i++)p.Validate(1);}));
        Assert.Equal(start.Operations+200,budget.Usage.Operations);
        Assert.Throws<InvalidOperationException>(()=>next.Validate(1));
        Assert.Throws<InvalidOperationException>(()=>p.BeginOperation(new CapacityOperationBudget(p.Profile)));
        Assert.Same(p.Profile,budget.Profile);
    }

    [Fact]
    public void CachedModelsUseTheCurrentArenaAndNeverTheFirstPolicyInstancesMeter()
    {
        var p=Policy(); var copy=Policy();
        using var first=new ExactProbeContext(new DbContextOptionsBuilder().UseNpgsql((string?)null).Options,p);
        using var second=new ExactProbeContext(new DbContextOptionsBuilder().UseNpgsql((string?)null).Options,copy);
        Assert.Same(first.Model,second.Model);
        var converter=second.Model.FindEntityType(typeof(ExactProbeRow))!.FindProperty("Money")!.GetValueConverter()!;
        var firstBudget=new CapacityOperationBudget(p.Profile);var secondBudget=new CapacityOperationBudget(copy.Profile);
        using(p.BeginOperation(firstBudget)) converter.ConvertToProvider(new MoneyUnits(7));
        var retained=firstBudget.Usage;
        using(copy.BeginOperation(secondBudget)) converter.ConvertToProvider(new MoneyUnits(8));
        Assert.Equal(retained,firstBudget.Usage); Assert.True(secondBudget.Usage.Operations>1);
        Assert.Throws<InvalidOperationException>(()=>converter.ConvertToProvider(new MoneyUnits(9)));
    }

    [Theory] [InlineData(false)] [InlineData(true)]
    public void ForcedSqlLiteralsCannotBypassTheMeterOrOutputQuota(bool oversized)
    {
        var p=Policy(oversized?ExactProviderFixture.Policy().Profile.Limits with {InputBytes=2000,OutputBytes=10000,EstimatedBytes=8_000_000}:null);
        using var operation=ExactProviderFixture.Operation(p);
        using var db=new ExactProbeContext(new DbContextOptionsBuilder().UseNpgsql((string?)null).Options,p);
        var value=oversized?(BigInteger.One<<65536)-1:new BigInteger(42);
        var query=db.Set<ExactProbeRow>().Where(x=>x.Coefficient==EF.Constant(value)).Select(x=>x.Id);
        if(oversized)Assert.Throws<CapacityExceededException>(()=>query.ToQueryString());
        else {Assert.Contains("42",query.ToQueryString());Assert.True(operation.Budget.Usage.OutputBytes>0);}
    }

    [Theory] [InlineData(-1)] [InlineData(0)] [InlineData(1)]
    public void AsymmetricRationalComponentCapsAreEnforcedExactly(int offset)
    {
        var p=Policy(ExactProviderFixture.Policy().Profile.Limits with {NumeratorBits=512,DenominatorBits=1024});
        using var operation=ExactProviderFixture.Operation(p);
        var n=(BigInteger.One<<512)-1+offset;var d=(BigInteger.One<<1024)-1+offset;
        foreach(var sign in new[]{1,-1})
            if(offset>0)Assert.Throws<ExactArithmeticLimitException>(()=>p.ValidateNumerator(sign*n));
            else Assert.Equal(sign*n,p.ValidateNumerator(sign*n));
        if(offset>0)Assert.Throws<ExactArithmeticLimitException>(()=>p.ValidateDenominator(d));
        else Assert.Equal(d,p.ValidateDenominator(d));
    }

    [Fact]
    public void DisposedOrReopenedArenasNeverResetConsumedResources()
    {
        var p=Policy();var budget=new CapacityOperationBudget(p.Profile);
        using(p.BeginOperation(budget))p.Validate(1);
        var before=budget.Usage;
        Assert.Throws<InvalidOperationException>(()=>p.FormatComponent(1));
        using(p.BeginOperation(budget))p.Validate(1);
        Assert.True(budget.Usage.Operations>before.Operations); Assert.True(budget.Usage.EstimatedBytes>before.EstimatedBytes);
    }

    [Theory]
    [MemberData(nameof(ExactProviderRegressionVectors.RationalPairs),MemberType=typeof(ExactProviderRegressionVectors))]
    public void CanonicalConstructorBoundaryPreservesOrRejectsTheWholePair(BigInteger n,BigInteger d,bool valid)
    {
        var p=Policy();using var operation=ExactProviderFixture.Operation(p);
        if(!valid){Assert.Throws<ArgumentException>(()=>p.ReadRational(n,d));return;}
        var r=p.ReadRational(n,d); var pair=ExactRationalComponents.From(r,p);
        Assert.Equal(n,pair.Numerator);Assert.Equal(d,pair.Denominator);Assert.Equal(r,pair.ToRational(p));
        Assert.Null(typeof(ExactRationalComponents).GetProperty("Numerator")!.SetMethod);
        Assert.Null(typeof(ExactRationalComponents).GetProperty("Denominator")!.SetMethod);
        Assert.Single(typeof(ExactRationalComponents).GetConstructors(BindingFlags.NonPublic|BindingFlags.Instance));
    }

    [Theory] [InlineData(0)] [InlineData(1)] [InlineData(2)] [InlineData(3)]
    [InlineData(4)] [InlineData(5)] [InlineData(6)] [InlineData(7)]
    public void ResourceBridgeRejectsEveryNegativeComponentWithoutChangingTheArena(int field)
    {
        var p=Policy();var budget=new CapacityOperationBudget(p.Profile);var before=budget.Usage;
        var request=field switch {
            0=>new ResourceRequirements(-1,0,0,0,0,0,0,0),1=>new(0,-1,0,0,0,0,0,0),
            2=>new(0,0,-1,0,0,0,0,0),3=>new(0,0,0,-1,0,0,0,0),
            4=>new(0,0,0,0,-1,0,0,0),5=>new(0,0,0,0,0,-1,0,0),
            6=>new(0,0,0,0,0,0,-1,0),_=>new(0,0,0,0,0,0,0,-1)
        };
        Assert.Throws<ArgumentOutOfRangeException>(()=>budget.ChargeResources(request));Assert.Equal(before,budget.Usage);
    }

    [Fact]
    public void TightArenaRejectsBeforeTheDriverDecodeIsCalled()
    {
        var p=Policy(ExactProviderFixture.Policy().Profile.Limits with {EstimatedBytes=8_000_000});
        using var operation=ExactProviderFixture.Operation(p);using var trap=new DecodeTrapReader(1);
        using var reader=Wrap(trap,p);
        var before=GC.GetAllocatedBytesForCurrentThread();
        Assert.Throws<CapacityExceededException>(()=>reader.GetFieldValue<BigInteger>(0));
        var allocated=GC.GetAllocatedBytesForCurrentThread()-before;
        Assert.Equal(0,trap.Decodes);Assert.InRange(allocated,0,16384);
        output.WriteLine($"Before: native decode allocated ~40.7 MB; after: decoder calls=0; rejection allocated={allocated} bytes.");
    }

    [Theory] [InlineData("object")] [InlineData("decimal")] [InlineData("double")]
    [InlineData("float")] [InlineData("string")] [InlineData("specific")]
    public void UntypedAndApproximateNumericGettersCannotBypassTheBoundary(string getter)
    {
        var p=Policy();using var operation=ExactProviderFixture.Operation(p);
        using var trap=new DecodeTrapReader(1);using var reader=Wrap(trap,p);
        Assert.Throws<NotSupportedException>(()=> {
            switch(getter){case "object":reader.GetValue(0);break;case "decimal":reader.GetDecimal(0);break;
                case "double":reader.GetDouble(0);break;case "float":reader.GetFloat(0);break;
                case "string":reader.GetString(0);break;default:reader.GetProviderSpecificValue(0);break;}
        });
        Assert.Equal(0,trap.Decodes);
    }

    [Fact]
    public void CachedNativeReadsChargeOnceAndRejectOversizedScalarsAfterPrepayment()
    {
        var p=Policy();using var operation=ExactProviderFixture.Operation(p);
        using(var trap=new DecodeTrapReader(7))
        using(var reader=Wrap(trap,p))
        {
            Assert.Equal(new BigInteger(7),reader.GetFieldValue<BigInteger>(0));
            var cost=operation.Budget.Usage;
            Assert.Equal(new BigInteger(7),reader.GetFieldValue<BigInteger>(0));
            Assert.Equal(1,trap.Decodes);Assert.Equal(cost,operation.Budget.Usage);
            Assert.True(cost.EstimatedBytes>100_000_000_000L);
        }
        using var large=new DecodeTrapReader(BigInteger.One<<65536);using var invalid=Wrap(large,p);
        Assert.Throws<ExactArithmeticLimitException>(()=>invalid.GetFieldValue<BigInteger>(0));Assert.Equal(1,large.Decodes);
    }

    [Fact]
    public async Task IndependentWorkerCannotOwnAnAlreadyActiveArena()
    {
        var p=Policy();var budget=new CapacityOperationBudget(p.Profile);using var operation=p.BeginOperation(budget);
        Task competitor;
        using(ExecutionContext.SuppressFlow()) competitor=Task.Run(()=>Assert.Throws<InvalidOperationException>(()=>p.BeginOperation(budget)));
        await competitor;
        Assert.Equal(new BigInteger(1),p.Validate(1));
    }

    private static DbDataReader Wrap(DbDataReader reader,ExactNumericPolicy policy)
        => (DbDataReader)Activator.CreateInstance(typeof(ExactNumericPolicy).Assembly.GetType(
            "TradeCore.Infrastructure.Persistence.ExactNumerics.ExactProviderDataReader",throwOnError:true)!,
            BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance,null,[reader,policy],null)!;

    // Unit-only instrumentation of the application/driver boundary, not PostgreSQL evidence.
    private sealed class DecodeTrapReader(BigInteger value) : DbDataReader
    {
        internal int Decodes;
        public override T GetFieldValue<T>(int ordinal){Decodes++;return (T)(object)value;}
        public override string GetDataTypeName(int ordinal)=>"numeric";
        public override int FieldCount=>1;public override bool HasRows=>true;public override bool IsClosed=>false;
        public override int Depth=>0;public override int RecordsAffected=>0;
        public override bool IsDBNull(int ordinal)=>false;public override bool Read()=>true;public override bool NextResult()=>false;
        public override string GetName(int ordinal)=>"n";public override int GetOrdinal(string name)=>0;
        public override Type GetFieldType(int ordinal)=>typeof(decimal);
        public override object this[int ordinal]=>throw new NotSupportedException();
        public override object this[string name]=>throw new NotSupportedException();
        public override object GetValue(int ordinal)=>throw new NotSupportedException();
        public override int GetValues(object[] values)=>throw new NotSupportedException();
        public override bool GetBoolean(int ordinal)=>throw new NotSupportedException();
        public override byte GetByte(int ordinal)=>throw new NotSupportedException();
        public override char GetChar(int ordinal)=>throw new NotSupportedException();
        public override DateTime GetDateTime(int ordinal)=>throw new NotSupportedException();
        public override decimal GetDecimal(int ordinal)=>throw new NotSupportedException();
        public override double GetDouble(int ordinal)=>throw new NotSupportedException();
        public override float GetFloat(int ordinal)=>throw new NotSupportedException();
        public override Guid GetGuid(int ordinal)=>throw new NotSupportedException();
        public override short GetInt16(int ordinal)=>throw new NotSupportedException();
        public override int GetInt32(int ordinal)=>throw new NotSupportedException();
        public override long GetInt64(int ordinal)=>throw new NotSupportedException();
        public override string GetString(int ordinal)=>throw new NotSupportedException();
        public override long GetBytes(int ordinal,long dataOffset,byte[]? buffer,int bufferOffset,int length)=>throw new NotSupportedException();
        public override long GetChars(int ordinal,long dataOffset,char[]? buffer,int bufferOffset,int length)=>throw new NotSupportedException();
        public override IEnumerator GetEnumerator()=>throw new NotSupportedException();
    }
}

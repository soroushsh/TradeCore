using System.Buffers.Binary;
using TradeCore.Application.FinancialArithmetic.Reservations;
using TradeCore.Infrastructure.Persistence.G02;

namespace TradeCore.UnitTests;

public sealed class RetentionBootstrapSealCodecTests
{
    private static RetentionObligationCertificate Certificate(RetentionBootstrapCodec.Artifacts f)
    {
        var id=f.Admission.Request.Identity;
        return new(id.Owner,id.ReservationId,f.Admission.Request.Epoch.EpochId,f.Dependencies.Version,f.Dependencies.Head,
            f.Dependencies.Nodes[0].Id,Guid.NewGuid(),id.ParentTradeId,id.StageId,Guid.NewGuid(),Guid.NewGuid(),int.MinValue,
            f.Dependencies.Nodes[0].Retained,1,f.Admission.Request.OperationId,f.Admission.Request.OperationId,Guid.NewGuid(),Guid.NewGuid());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FullOriginalSealKeepsOldBootstrapBytesAndExactOpaqueCertificate(bool wide)
    {
        var f=RetentionBootstrapCodecTests.Fixture(wide);var c=Certificate(f);var original=RetentionBootstrapCodec.Encode(f);
        var bytes=RetentionBootstrapSealCodec.Encode(f,[c]);var copy=RetentionBootstrapSealCodec.Decode(bytes);
        Assert.Equal(c,Assert.Single(copy.Obligations));Assert.Equal(original,RetentionBootstrapCodec.Encode(copy.Original));
        Assert.Equal("TBS2\0"u8.ToArray(),bytes.AsSpan(0,5).ToArray());
        Assert.Equal(original.Length,BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(5,4)));
        Assert.Equal(original,bytes.AsSpan(9,original.Length).ToArray());
        Assert.Equal(bytes,RetentionBootstrapSealCodec.Encode(copy.Original,copy.Obligations));
        Assert.Empty(RetentionBootstrapSealCodec.Decode(original).Obligations);
        var work=RetentionBootstrapSealCodec.Charge(bytes,copy,new());
        Assert.Equal(5L*bytes.Length+RetentionRecordCodec.EncodeObligation(c).Length+RetentionRecordCodec.EncodeObligationVector(c.Retained).Length,work.Bytes);
        Assert.Equal(16,work.Identifiers);Assert.Equal(15*16+System.Text.Encoding.UTF8.GetByteCount(c.MemberId),work.IdentifierBytes);
        Assert.Equal(1,work.Records);Assert.Equal(2,work.Vectors);Assert.Equal(64,work.Checks);
        Assert.Throws<ArgumentException>(()=>RetentionBootstrapSealCodec.Charge(bytes,copy,new(Bytes:100_000-work.Units+1)));
        var continued=RetentionBootstrapSealCodec.Charge(bytes,copy,new(StagePasses:2));Assert.Equal(2,continued.StagePasses);
    }

    [Theory]
    [InlineData("owner")]
    [InlineData("root")]
    [InlineData("member")]
    [InlineData("vector")]
    [InlineData("head")]
    [InlineData("version")]
    [InlineData("empty-position")]
    [InlineData("duplicate")]
    [InlineData("truncated")]
    [InlineData("trailing")]
    [InlineData("oversized-count")]
    public void ContradictoryOrMalformedOriginalObligationCannotAuthenticateItself(string variant)
    {
        var f=RetentionBootstrapCodecTests.Fixture();var c=Certificate(f);
        if(variant is "truncated" or "trailing" or "oversized-count")
        {
            var bytes=RetentionBootstrapSealCodec.Encode(f,[c]);
            if(variant=="truncated")bytes=bytes[..^1];
            if(variant=="trailing")bytes=[..bytes,0];
            if(variant=="oversized-count")BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(9+RetentionBootstrapCodec.Encode(f).Length,4),33);
            Assert.Throws<ArgumentException>(()=>RetentionBootstrapSealCodec.Decode(bytes));return;
        }
        var changed=variant switch
        {
            "owner"=>c with{Owner=c.Owner with{UserId=Guid.NewGuid()}},
            "root"=>c with{DependencyHead=Guid.NewGuid()},
            "member"=>c with{MemberId="orphan"},
            "vector"=>c with{Retained=ReservationAmounts.Zero},
            "head"=>c with{Head=Guid.NewGuid()},
            "version"=>c with{Version=2},
            "empty-position"=>c with{PositionId=Guid.Empty},
            _=>c
        };
        Assert.Throws<ArgumentException>(()=>RetentionBootstrapSealCodec.Encode(f,variant=="duplicate"?[c,c]:[changed]));
    }

    [Fact]
    public void ObligationMemberFieldRejectsOversizeLengthBeforeReadingPayload()
    {
        var f=RetentionBootstrapCodecTests.Fixture();var c=Certificate(f);var bytes=RetentionRecordCodec.EncodeObligation(c);
        // Header6 + Owner48 + reservation16 + epoch16 + dependencyVersion8 + dependencyHead16.
        const int memberLengthOffset=110;
        Assert.Equal(c.MemberId.Length,BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(memberLengthOffset,4)));
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(memberLengthOffset,4),257);
        Assert.Throws<ArgumentException>(()=>RetentionRecordCodec.DecodeObligation(bytes));
    }
}

using System.Text.Json;
using TradeCore.Infrastructure.Persistence.G02;

namespace TradeCore.UnitTests;

public sealed class IsolatedRetentionAdminApplicationTests
{
    [Fact]
    public void CompleteOriginalHistoryProjectionRetainsExactOriginalBytesAndCannotCreatePermit()
    {
        var original=RetentionAttemptProtocolTests.Start();
        using var json=JsonDocument.Parse(JsonSerializer.Serialize(new{status=1,held=false,facts=new[]{new{ordinal=0,kind=1,evidence=Convert.ToBase64String(original.Encode())}}}));
        var result=IsolatedRetentionAdminApplication.ReadHistoryData(json.RootElement,original);
        Assert.Equal(original.Encode(),result.Facts[0].Evidence.ToArray());Assert.Equal(0,result.OrdinaryCount);Assert.Null(result.DecisionData);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(12)]
    public void HistoryArrayBoundsRejectBeforeDecodingAnyFact(int count)
    {
        using var json=JsonDocument.Parse(JsonSerializer.Serialize(new{facts=Enumerable.Repeat(new{evidence="not base64"},count)}));
        Assert.Throws<InvalidOperationException>(()=>IsolatedRetentionAdminApplication.ReadHistoryData(json.RootElement,RetentionAttemptProtocolTests.Start()));
    }

    [Fact]
    public void EncodedEvidenceCeilingRejectsBeforeLargeBase64Decode()
    {
        using var json=JsonDocument.Parse(JsonSerializer.Serialize(new{facts=new[]{new{evidence=new string('A',200001)}}}));
        Assert.Throws<InvalidOperationException>(()=>IsolatedRetentionAdminApplication.ReadHistoryData(json.RootElement,RetentionAttemptProtocolTests.Start()));
    }

    [Fact]
    public void CrossOriginalBytesCannotPassHistoryCapture()
    {
        var first=RetentionAttemptProtocolTests.Start();
        var second=RetentionAttemptStart.Create(first.Context,Guid.NewGuid(),first.StartedUtc,first.Envelope,
            RetentionRecordCodec.DecodeCommand(first.Command.ToArray()),first.Work,first.CodecWork);
        using var json=JsonDocument.Parse(JsonSerializer.Serialize(new{status=1,held=false,facts=new[]{new{ordinal=0,kind=1,evidence=Convert.ToBase64String(first.Encode())}}}));
        Assert.Throws<ArgumentException>(()=>IsolatedRetentionAdminApplication.ReadHistoryData(json.RootElement,second));
    }

    [Fact]
    public async Task MissingConnectedBoundaryCannotApplyData()
        =>await Assert.ThrowsAsync<ArgumentNullException>(()=>IsolatedRetentionAdminApplication.ApplyAsync(null!,null!,null!,null!,null!));
}

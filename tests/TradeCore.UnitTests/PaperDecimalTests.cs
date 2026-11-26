using TradeCore.Application.Paper;

namespace TradeCore.UnitTests;

public class PaperDecimalTests
{
    [Theory]
    [InlineData("0.0000000001", true)]
    [InlineData("0.00000000001", false)]
    [InlineData("1.00000000000", true)]
    [InlineData("999999999999999999", true)]
    [InlineData("-999999999999999999", true)]
    [InlineData("1000000000000000000", false)]
    public void RejectsUnsupportedScaleAndMagnitude(string text, bool supported)
    {
        var value = decimal.Parse(text, System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(supported, PaperDecimal.IsSupported(value));
    }
}

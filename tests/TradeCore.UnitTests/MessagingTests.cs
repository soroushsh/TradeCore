using System.Globalization;
using TradeCore.Messaging;
namespace TradeCore.UnitTests;

public sealed class MessagingTests
{
    private readonly IMessageBuilder builder = new MessageBuilder(new MessageLocalizationService(),new MessageTemplateRenderer(new MessageFormatter()));
    private static MessageContext Context(string reason="reason") => new(new Dictionary<string,MessageValue> {
        ["User"]=new TextValue("A"), ["Symbol"]=new TextValue("BTCUSDT"), ["Direction"]=new TextValue("LONG"), ["Reason"]=new TextValue(reason), ["Quantity"]=new DecimalValue(1.25m), ["Filled"]=new DecimalValue(.5m), ["Price"]=new MoneyValue(100.25m,"USDT"), ["Pnl"]=new MoneyValue(-12.5m,"USDT"), ["Amount"]=new MoneyValue(50m,"USDT"), ["Exchange"]=new TextValue("Paper") },TimeZoneInfo.Utc,[new MessageAction("Confirm","confirm")]);
    [Theory]
    [InlineData("Welcome")] [InlineData("SignalReceived")] [InlineData("TradeOpened")] [InlineData("TradeRejected")] [InlineData("TradePartiallyFilled")] [InlineData("StopLossUpdated")] [InlineData("TakeProfitReached")] [InlineData("PositionClosed")] [InlineData("DailyLossLimitReached")] [InlineData("ExchangeDisconnected")] [InlineData("ExecutionFailed")] [InlineData("ManualConfirmationRequired")]
    public void TemplatesAreLocalizedInBothLanguages(string key) { var en=builder.Build(key,"en-US",Context()); var fa=builder.Build(key,"fa-IR",Context()); Assert.Equal(TextDirection.LeftToRight,en.Direction); Assert.Equal(TextDirection.RightToLeft,fa.Direction); Assert.NotEqual(en.Content,fa.Content); Assert.DoesNotContain("{Symbol}",en.Content); Assert.NotEqual(en.Actions[0].Label,fa.Actions[0].Label); }
    [Fact] public void MissingPlaceholdersAndUnsupportedLocalesAreRejected() { Assert.Equal("missing_placeholder",Assert.Throws<MessageTemplateException>(()=>builder.Build("Welcome","en-US",new(new Dictionary<string,MessageValue>(),TimeZoneInfo.Utc,[]))).Code); Assert.Equal("unsupported_locale",Assert.Throws<MessageTemplateException>(()=>builder.Build("Welcome","fr-FR",Context())).Code); }
    [Fact] public void ValuesArePlainTextAndNotRecursivelyInterpolated() { var content=builder.Build("TradeRejected","en-US",Context("<script>{User}</script>")).Content; Assert.Contains("<script>{User}</script>",content); }
    [Fact] public void LongMessagesArePreserved() { var text=new string('x',50000); Assert.Contains(text,builder.Build("TradeRejected","fa-IR",Context(text)).Content); }
    [Fact] public void FormatterUsesCultureForNumbersMoneyPercentageAndTime() { var f=new MessageFormatter(); var en=CultureInfo.GetCultureInfo("en-US"); var fa=CultureInfo.GetCultureInfo("fa-IR"); Assert.Equal("1,234.50 USDT",f.Format(new MoneyValue(1234.5m,"USDT"),en,TimeZoneInfo.Utc)); Assert.NotEqual(f.Format(new MoneyValue(1234.5m,"USDT"),en,TimeZoneInfo.Utc),f.Format(new MoneyValue(1234.5m,"USDT"),fa,TimeZoneInfo.Utc)); Assert.Contains("12.50",f.Format(new PercentValue(.125m),en,TimeZoneInfo.Utc)); Assert.NotEqual(f.Format(new TimestampValue(new DateTimeOffset(2025,3,21,12,0,0,TimeSpan.Zero)),en,TimeZoneInfo.Utc),f.Format(new TimestampValue(new DateTimeOffset(2025,3,21,12,0,0,TimeSpan.Zero)),fa,TimeZoneInfo.Utc)); Assert.Equal("invalid_value",Assert.Throws<MessageTemplateException>(()=>f.Format(new MoneyValue(1m,"<bad>"),en,TimeZoneInfo.Utc)).Code); }
}


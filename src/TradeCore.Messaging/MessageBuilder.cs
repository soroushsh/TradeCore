using System.Globalization;
using System.Resources;
using System.Text.RegularExpressions;
namespace TradeCore.Messaging;

public static class MessageTemplateCatalog
{
    private static readonly HashSet<string> Keys = new(StringComparer.Ordinal) { "Welcome", "SignalReceived", "TradeOpened", "TradeRejected", "TradePartiallyFilled", "StopLossUpdated", "TakeProfitReached", "PositionClosed", "DailyLossLimitReached", "ExchangeDisconnected", "ExecutionFailed", "ManualConfirmationRequired" };
    public static MessageTemplate Get(string key) => Keys.Contains(key) ? new(key) : throw new MessageTemplateException("unknown_template");
}
public sealed class MessageLocalizationService : IMessageLocalizationService
{
    private static readonly ResourceManager Resources = new("TradeCore.Messaging.Templates", typeof(MessageLocalizationService).Assembly);
    public string Get(string key, string locale)
    {
        if (locale is not ("en-US" or "fa-IR")) throw new MessageTemplateException("unsupported_locale");
        return Resources.GetString(key, CultureInfo.GetCultureInfo(locale)) ?? throw new MessageTemplateException("missing_translation");
    }
}
public sealed class MessageFormatter
{
    public string Format(MessageValue value, CultureInfo culture, TimeZoneInfo zone)
    {
        static string Number(decimal number, int digits, CultureInfo culture) => digits is >= 0 and <= 10 ? number.ToString("N" + digits, culture) : throw new MessageTemplateException("invalid_precision");
        return value switch {
            TextValue t when t.Value is not null => t.Value,
            DecimalValue n => Number(n.Value,n.FractionDigits,culture),
            MoneyValue m when m.Currency is not null && Regex.IsMatch(m.Currency, "^[A-Z0-9]{2,10}$", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100)) => Number(m.Value,m.FractionDigits,culture) + " " + m.Currency,
            PercentValue p when p.FractionDigits is >= 0 and <= 10 => p.Fraction.ToString("P" + p.FractionDigits,culture),
            TimestampValue t => TimeZoneInfo.ConvertTime(t.Value,zone).ToString("g",culture),
            _ => throw new MessageTemplateException("invalid_value")
        };
    }
}
public sealed class MessageTemplateRenderer(MessageFormatter formatter) : IMessageTemplateRenderer
{
    private static readonly Regex Placeholder = new(@"\{([A-Za-z][A-Za-z0-9_]*)\}", RegexOptions.CultureInvariant | RegexOptions.Compiled, TimeSpan.FromMilliseconds(100));
    public string Render(string template, MessageContext context, string locale)
    {
        var culture=CultureInfo.GetCultureInfo(locale);
        return Placeholder.Replace(template, match => context.Values.TryGetValue(match.Groups[1].Value,out var value) ? formatter.Format(value,culture,context.TimeZone) : throw new MessageTemplateException("missing_placeholder"));
    }
}
public sealed class MessageBuilder(IMessageLocalizationService localization, IMessageTemplateRenderer renderer) : IMessageBuilder
{
    public MessageResult Build(string templateKey, string locale, MessageContext context)
    {
        var template=MessageTemplateCatalog.Get(templateKey);
        var content=renderer.Render(localization.Get(template.Key,locale),context,locale);
        var actions=context.Actions.Select(a=>new RenderedAction(localization.Get("Action_"+a.LabelKey,locale),a.Value)).ToArray();
        return new MessageResult(content,locale,locale=="fa-IR" ? TextDirection.RightToLeft : TextDirection.LeftToRight,actions);
    }
}

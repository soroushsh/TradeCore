namespace TradeCore.Messaging;

public enum TextDirection { LeftToRight, RightToLeft }
public abstract record MessageValue;
public sealed record TextValue(string Value) : MessageValue;
public sealed record DecimalValue(decimal Value, int FractionDigits = 2) : MessageValue;
public sealed record MoneyValue(decimal Value, string Currency, int FractionDigits = 2) : MessageValue;
public sealed record PercentValue(decimal Fraction, int FractionDigits = 2) : MessageValue;
public sealed record TimestampValue(DateTimeOffset Value) : MessageValue;
public sealed record MessageAction(string LabelKey, string Value);
public sealed record RenderedAction(string Label, string Value);
public sealed record MessageContext(IReadOnlyDictionary<string, MessageValue> Values, TimeZoneInfo TimeZone, IReadOnlyList<MessageAction> Actions);
public sealed record MessageTemplate(string Key);
public sealed record MessageResult(string Content, string Locale, TextDirection Direction, IReadOnlyList<RenderedAction> Actions);
public interface IMessageLocalizationService { string Get(string key, string locale); }
public interface IMessageTemplateRenderer { string Render(string template, MessageContext context, string locale); }
public interface IMessageBuilder { MessageResult Build(string templateKey, string locale, MessageContext context); }
public sealed record NotificationRequest(Guid UserId, string Channel, string IdempotencyKey, MessageResult Message);
public interface INotificationDispatcher { Task EnqueueAsync(NotificationRequest request, CancellationToken cancellationToken); }
/// <summary>Deliveries must be idempotent by deliveryId; unknown external outcomes require reconciliation before retry.</summary>
public interface INotificationChannel { string Name { get; } Task DeliverAsync(Guid userId, Guid deliveryId, Guid lease, MessageResult message, CancellationToken cancellationToken); }

public sealed class MessageTemplateException(string code) : Exception(code) { public string Code { get; } = code; }



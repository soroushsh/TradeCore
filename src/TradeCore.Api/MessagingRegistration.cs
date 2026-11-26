using TradeCore.Infrastructure.Messaging;
using TradeCore.Messaging;

namespace TradeCore.Api;

public static class MessagingRegistration
{
    public static IServiceCollection AddTradeCoreMessaging(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<TimeProvider>(TimeProvider.System);
        services.AddSingleton<MessageFormatter>();
        services.AddSingleton<IMessageLocalizationService, MessageLocalizationService>();
        services.AddSingleton<IMessageTemplateRenderer, MessageTemplateRenderer>();
        services.AddSingleton<IMessageBuilder, MessageBuilder>();
        services.AddScoped<INotificationChannel, InAppNotificationChannel>();
        services.AddScoped<INotificationDispatcher, NotificationDispatcher>();
        services.AddScoped<NotificationProcessor>();
        if (configuration.GetValue("Messaging:WorkerEnabled", true))
            services.AddHostedService<NotificationWorker>();
        return services;
    }
}

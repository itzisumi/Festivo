using CloudNative.CloudEvents;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;
using NotificationService.Hubs;
using Shared.Messaging;
using Shared.RabbitMq;

namespace NotificationService.Messaging;

public class EventConsumer : BackgroundService
{
    private readonly RabbitMqOptions _opts;
    private readonly IHubContext<NotificationHub> _hub;
    private readonly IRabbitMqConnectionProvider _provider;
    private static readonly HashSet<string> _seenEventIds = new();
    public EventConsumer(
        IOptions<RabbitMqOptions> opts,
        IHubContext<NotificationHub> hub,
        IRabbitMqConnectionProvider provider)
    {
        _opts = opts.Value;
        _hub = hub;
        _provider = provider;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var caller = new RabbitMqCaller<CloudEvent>(_provider, _opts);

        caller.SetCustomDeserialize(CloudEventJson.Deserialize);

        await caller.ActivatedReceiver((cloudEvent, o, e) =>
        {
            Console.WriteLine(">>> EVENT RECEIVED: " + cloudEvent?.Type);

            if (cloudEvent?.Type == null || cloudEvent.Time == null)
                return false;
            if (!_seenEventIds.Add(cloudEvent.Id))
            {
                Console.WriteLine(">>> DUPLICATE EVENT IGNORED: " + cloudEvent.Id);
                return true; 
            }

            var description = NotificationDescriptionFactory.Create(cloudEvent);
            
            _ = Task.Run(async () =>
            {
                try
                {
                    Console.WriteLine(">>> PUSHING TO SIGNALR");

                    await _hub.Clients
                        .Group(NotificationHub.GroupName)
                        .SendAsync(
                            "ReceiveNotification",
                            new
                            {
                                eventType = cloudEvent.Type,
                                timestamp = cloudEvent.Time,
                                description
                            }
                        );
                }
                catch (Exception ex)
                {
                    Console.WriteLine("SignalR push failed: " + ex.Message);
                }
            });

            return true;
        });

    }
}

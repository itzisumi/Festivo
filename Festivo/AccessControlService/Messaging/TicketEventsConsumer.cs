using System.Text;
using System.Text.Json;
using AccessControlService.Database.Entities;
using AccessControlService.Database.Repositories;
using CloudNative.CloudEvents;
using CloudNative.CloudEvents.SystemTextJson;
using Microsoft.Extensions.Options;
using Shared;
using Shared.Contracts.Events;
using Shared.Messaging;
using Shared.RabbitMq;

namespace AccessControlService.Messaging
{
    public class TicketEventsConsumer : BackgroundService
    {
        private readonly RabbitMqOptions _opts;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IRabbitMqConnectionProvider _provider;

        public TicketEventsConsumer(
            IOptions<RabbitMqOptions> opts,
            IServiceScopeFactory scopeFactory,
            IRabbitMqConnectionProvider provider)
        {
            _opts = opts.Value;
            _scopeFactory = scopeFactory;
            _provider = provider;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var caller = new RabbitMqCaller<CloudEvent>(_provider, _opts);
            caller.SetCustomDeserialize(CloudEventJson.Deserialize);

            await caller.ActivatedReceiver((cloudEvent, o, e) =>
            {
                using var scope = _scopeFactory.CreateScope();
                var statusRepo = scope.ServiceProvider
                    .GetRequiredService<TicketStatusRepository>();

                Console.WriteLine(">>> EVENT RECEIVED: " + cloudEvent?.Type);

                if (cloudEvent == null)
                    return true;

                try
                {
                    switch (cloudEvent.Type)
                    {
                        case EventTypes.TicketPurchasedV1:
                        {
                            var data = CloudEventJson.GetData<TicketPurchasedV1>(cloudEvent);

                            statusRepo.AddAsync(new TicketStatus
                            {
                                TicketId = data.TicketId,
                                TicketCode = data.TicketCode,
                                IsInside = false,
                                LastGateId = "",
                                LastUpdatedAt = DateTime.UtcNow
                            }).GetAwaiter().GetResult();

                            Console.WriteLine(
                                $"[AccessControl] Registered ticket {data.TicketId} code={data.TicketCode}");
                            break;
                        }

                        case EventTypes.TicketRefundedV1:
                        {
                            var refunded = CloudEventJson.GetData<TicketRefundedV1>(cloudEvent);

                            var status = statusRepo
                                .FindAsync(t => t.TicketCode == refunded.TicketCode)
                                .GetAwaiter().GetResult()
                                .FirstOrDefault();

                            if (status != null)
                            {
                                status.IsInside = false;
                                status.LastUpdatedAt = DateTime.UtcNow;

                                statusRepo.UpdateAsync(status)
                                    .GetAwaiter().GetResult();
                            }

                            break;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error processing message: {ex.Message}");
                }

                return true;
            });
        }
    }
}

using CloudNative.CloudEvents;
using CrowdMonitorService.Domain;
using Microsoft.Extensions.Options;
using Shared;
using Shared.Contracts.Events;
using Shared.Messaging;
using Shared.RabbitMq;

namespace CrowdMonitorService.Messaging;
public class AccessEventsConsumer : BackgroundService
{
    private readonly RabbitMqCaller<CloudEvent> _caller;
    private readonly StageOccupancyStore _store;

    public AccessEventsConsumer(
        IOptions<RabbitMqOptions> opts,
        StageOccupancyStore store,
        IRabbitMqConnectionProvider provider)
    {
        var o = opts.Value;
        _store = store;

        _caller = new RabbitMqCaller<CloudEvent>(provider, o);

        _caller.SetCustomDeserialize(CloudEventJson.Deserialize);
        _caller.SetCustomSerialize(CloudEventJson.Serialize);

    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await _caller.ActivatedReceiver((cloudEvent,o,e) =>
        {
            if (cloudEvent == null)
                return true;
            Console.WriteLine($"[CrowdMonitor] RECEIVED EVENT: {cloudEvent.Type}");


            try
            {
                switch (cloudEvent.Type)
                {
                    case EventTypes.EntryGrantedV1:
                    {
                        throw new Exception("DLQ TEST: forced failure");
                        var data = CloudEventJson.GetData<EntryGrantedV1>(cloudEvent);
                        var stageId = data.GateId;

                        _store.Increment(stageId);

                        var (cur, cap) = _store.Get(stageId);

                        var evt = CloudEventFactory.Create(
                            EventTypes.OccupancyUpdatedV1,
                            "crowdmonitor",
                            stageId,
                            new OccupancyUpdatedV1(
                                stageId,
                                cur,
                                cap,
                                DateTimeOffset.UtcNow)
                        );

                        _caller.SendMsg(evt).Wait();
                        return true;
                    } 

                    case EventTypes.ExitGrantedV1:
                    {
                        var data = CloudEventJson.GetData<ExitGrantedV1>(cloudEvent);
                        var stageId = data.GateId;

                        _store.Decrement(stageId);

                        var (cur, cap) = _store.Get(stageId);

                        var evt = CloudEventFactory.Create(
                            EventTypes.OccupancyUpdatedV1,
                            "crowdmonitor",
                            stageId,
                            new OccupancyUpdatedV1(
                                stageId,
                                cur,
                                cap,
                                DateTimeOffset.UtcNow)
                        );

                        _caller.SendMsg(evt).Wait();
                        return true;
                    }

                    default:
                        // uninteressantes Event --> ACK, aber KEINE State-Änderung
                        return true;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("[CrowdMonitor] Error processing event");
                Console.WriteLine(ex);
                return false; // NACK -> DLQ
            }
        });

    }

}

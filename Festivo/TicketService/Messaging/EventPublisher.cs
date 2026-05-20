using CloudNative.CloudEvents;
using Microsoft.Extensions.Options;
using Shared;
using Shared.Messaging;
using Shared.RabbitMq;

namespace TicketService.Messaging;

public class EventPublisher
{
    private readonly RabbitMqCaller<CloudEvent> _caller;

    public EventPublisher(IOptions<RabbitMqOptions> opts, IRabbitMqConnectionProvider provider)
    {
        var o = opts.Value;

        _caller = new RabbitMqCaller<CloudEvent>(provider, o);

        _caller.SetCustomSerialize(CloudEventJson.Serialize);
        _caller.SetCustomDeserialize(CloudEventJson.Deserialize);
    }

    public async Task PublishAsync(CloudEvent cloudEvent)
    {
        await _caller.SendMsg(cloudEvent);
    }
}

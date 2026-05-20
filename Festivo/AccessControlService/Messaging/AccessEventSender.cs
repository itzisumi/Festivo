using CloudNative.CloudEvents;
using Microsoft.Extensions.Options;
using Shared;
using Shared.Messaging;
using Shared.RabbitMq;

namespace AccessControlService.Messaging;

public class AccessEventSender : IDisposable
{
    private readonly RabbitMqCaller<CloudEvent> _caller;

    public AccessEventSender(IOptions<RabbitMqOptions> opts, IRabbitMqConnectionProvider provider)
    {
        var o = opts.Value;

        _caller = new RabbitMqCaller<CloudEvent>(provider, o);

        _caller.SetCustomSerialize(CloudEventJson.Serialize);
    }

    public Task PublishAsync(CloudEvent evt)
        => _caller.SendMsg(evt);

    public void Dispose() => _caller.Dispose();
}

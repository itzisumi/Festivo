using CloudNative.CloudEvents;
using Microsoft.Extensions.Options;
using OrchestratorService.Sagas;
using Shared.Contracts.SagaEvents;
using Shared.Messaging;
using Shared.RabbitMq;

namespace OrchestratorService.Messaging;

public class SagaEventPublisher : IDisposable
{
    private readonly RabbitMqCaller<CloudEvent> _caller;

    public SagaEventPublisher(IOptions<RabbitMqOptions> opts, IRabbitMqConnectionProvider provider)
    {
        var o = opts.Value;

        _caller = new RabbitMqCaller<CloudEvent>(provider, o);

        _caller.SetCustomSerialize(CloudEventJson.Serialize);
    }

    public Task PublishSagaStartedAsync(EntrySagaState saga)
    {
        var evt = new SagaStartedV1(
            saga.SagaId,
            saga.TicketId,
            saga.TicketCode,
            saga.CreatedAt
        );

        return PublishAsync(EventTypes.SagaStartedV1, saga, evt);
    }

    public Task PublishStepCompletedAsync(EntrySagaState saga, string step, string outcome)
    {
        var evt = new SagaStepCompletedV1(
            saga.SagaId,
            saga.TicketId,
            step,
            outcome,
            DateTimeOffset.UtcNow
        );

        return PublishAsync(EventTypes.SagaStepCompletedV1, saga, evt);
    }

    public Task PublishCompensatedAsync(EntrySagaState saga, string compensation, string reason)
    {
        var evt = new SagaCompensatedV1(
            saga.SagaId,
            saga.TicketId,
            compensation,
            reason,
            DateTimeOffset.UtcNow
        );

        return PublishAsync(EventTypes.SagaCompensatedV1, saga, evt);
    }

    public Task PublishCompletedAsync(EntrySagaState saga, string result)
    {
        var evt = new SagaCompletedV1(
            saga.SagaId,
            saga.TicketId,
            result,
            DateTimeOffset.UtcNow
        );

        return PublishAsync(EventTypes.SagaCompletedV1, saga, evt);
    }

    public Task PublishFailedAsync(EntrySagaState saga, string error)
    {
        var evt = new SagaFailedV1(
            saga.SagaId,
            saga.TicketId,
            error,
            DateTimeOffset.UtcNow
        );

        return PublishAsync(EventTypes.SagaFailedV1, saga, evt);
    }

    private Task PublishAsync<T>(string type, EntrySagaState saga, T evt)
        where T : notnull
    {
        var cloudEvent = CloudEventFactory.Create(
            type,
            "orchestrator",
            saga.SagaId.ToString(),
            evt
        );

        return _caller.SendMsg(cloudEvent);
    }

    public void Dispose() => _caller.Dispose();
}

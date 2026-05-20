namespace Shared.Contracts.SagaEvents;

public record SagaStepCompletedV1(
    Guid SagaId,
    Guid TicketId,
    string Step,
    string Outcome,
    DateTimeOffset At
);
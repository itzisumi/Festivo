namespace Shared.Contracts.SagaEvents;

public record SagaCompensatedV1(
    Guid SagaId,
    Guid TicketId,
    string Compensation,
    string Reason,
    DateTimeOffset At
);
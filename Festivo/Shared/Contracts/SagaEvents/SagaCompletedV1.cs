namespace Shared.Contracts.SagaEvents;

public record SagaCompletedV1(
    Guid SagaId,
    Guid TicketId,
    string Result,
    DateTimeOffset CompletedAt
);
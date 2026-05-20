using OrchestratorService.Sagas.Status;

namespace OrchestratorService.Sagas;

public class EntrySagaState
{
    public Guid SagaId { get; init; }
    public Guid TicketId { get; init; }
    public string TicketCode { get; init; } = "";
    public SagaStatus Status { get; set; } = SagaStatus.Started;
    public string? Result { get; set; }
    public string? StageName { get; set; }
    public string? ArtistName { get; set; }
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Events/Steps nd doppelt verarbeiten
    public HashSet<string> ProcessedEventIds { get; set; } = new();
}

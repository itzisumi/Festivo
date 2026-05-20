namespace OrchestratorService.Database.Entities;

public partial class EntrySaga
{
    public Guid SagaId { get; set; }

    public Guid TicketId { get; set; }

    public string TicketCode { get; set; } = null!;

    public string Status { get; set; } = null!;

    public string? Result { get; set; }
    
    public string? StageName { get; set; }
    
    public string? ArtistName { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public string ProcessedEventIds { get; set; } = null!;
}

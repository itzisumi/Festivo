
namespace AccessControlService.Database.Entities;

public partial class TicketStatus
{
    public Guid TicketId { get; set; }

    public string TicketCode { get; set; } = null!;

    public bool IsInside { get; set; }

    public string LastGateId { get; set; } = null!;

    public DateTime LastUpdatedAt { get; set; }
}

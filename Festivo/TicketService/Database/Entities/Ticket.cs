
namespace TicketService.Database.Entities;

public partial class Ticket
{
    public Guid TicketId { get; set; }

    public string TicketCode { get; set; } = null!;

    public string Status { get; set; } = null!;

    public DateTime PurchasedAt { get; set; }
    
    public virtual OutboxTicket? OutboxTicket { get; set; }
}

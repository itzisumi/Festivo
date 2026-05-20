using System;
using System.Collections.Generic;

namespace TicketService.Database.Entities;

public partial class OutboxTicket
{
    public Guid TicketId { get; set; }

    public bool Sent { get; set; }

    public virtual Ticket Ticket { get; set; } = null!;
}

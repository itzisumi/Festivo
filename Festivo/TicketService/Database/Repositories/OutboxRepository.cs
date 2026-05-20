using TicketService.Database.DbContext;
using TicketService.Database.Entities;

namespace TicketService.Database.Repositories;

public class OutboxRepository:ARepository<OutboxTicket>
{
    public OutboxRepository(Context context) : base(context)
    {
    }
}
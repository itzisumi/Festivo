using TicketService.Database.DbContext;
using TicketService.Database.Entities;

namespace TicketService.Database.Repositories;

public class TicketRepository:ARepository<Ticket>
{
    public TicketRepository(Context context) : base(context)
    {
    }
}
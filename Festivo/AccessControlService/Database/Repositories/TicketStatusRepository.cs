using AccessControlService.Database.DbContext;
using AccessControlService.Database.Entities;

namespace AccessControlService.Database.Repositories;

public class TicketStatusRepository:ARepository<TicketStatus>
{
    public TicketStatusRepository(Context context) : base(context)
    {
    }
}
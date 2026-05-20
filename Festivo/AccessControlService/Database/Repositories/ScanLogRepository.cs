using AccessControlService.Database.DbContext;
using AccessControlService.Database.Entities;
using AccessControlService.Database.Entities;

namespace AccessControlService.Database.Repositories;

public class ScanLogRepository:ARepository<ScanLog>
{
    public ScanLogRepository(Context context) : base(context)
    {
    }
}
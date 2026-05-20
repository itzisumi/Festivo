using OrchestratorService.Database.Entities;

namespace OrchestratorService.Database.Repositories;

public class EntrySagasRepository : ARepository<EntrySaga>
{
    public EntrySagasRepository(Context.Context context) : base(context)
    {
        
    }
}
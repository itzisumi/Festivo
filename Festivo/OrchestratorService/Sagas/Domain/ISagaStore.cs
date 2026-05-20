using OrchestratorService.Sagas;

namespace OrchestratorService;

public interface ISagaStore
{
    EntrySagaState? Get(Guid ticketId);
    EntrySagaState? FindByCode(string ticketCode);
    void Save(EntrySagaState saga);
}

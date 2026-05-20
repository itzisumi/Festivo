namespace OrchestratorService.Sagas.Status;

public enum SagaStatus
{
    Started,
    EntryGranted,
    EntryDeniedSystem,
    RefundRequested,
    Refunded,
    Completed,
    Failed
}
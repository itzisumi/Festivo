namespace Shared.Messaging;

/// <summary>
/// Canonical CloudEvent type names used across all services.
/// Versioning strategy: semantic version in event name (*.v1).
/// </summary>
public static class EventTypes
{
    // Ticket lifecycle
    public const string TicketPurchasedV1 = "festivo.ticket.purchased.v1";
    public const string TicketRefundedV1  = "festivo.ticket.refunded.v1";

    // Access control
    public const string EntryGrantedV1 = "festivo.entry.granted.v1";
    public const string EntryDeniedV1 = "festivo.entry.denied.v1";
    public const string EntryRequestedV1 = "festivo.gate.entry.requested.v1";
    
    public const string ExitGrantedV1    = "festivo.gate.exit.granted.v1";
    public const string ExitDeniedV1     = "festivo.gate.exit.denied.v1";

    // Crowd monitoring
    public const string OccupancyUpdatedV1 = "festivo.occupancy.updated.v1";
    public const string CapacityWarningV1 = "festivo.capacity.warning.v1";
    
    // saga status
    public const string SagaStartedV1       = "festivo.saga.started.v1";
    public const string SagaStepCompletedV1 = "festivo.saga.step.completed.v1";
    public const string SagaCompensatedV1   = "festivo.saga.compensated.v1";
    public const string SagaCompletedV1     = "festivo.saga.completed.v1";
    public const string SagaFailedV1        = "festivo.saga.failed.v1";
}
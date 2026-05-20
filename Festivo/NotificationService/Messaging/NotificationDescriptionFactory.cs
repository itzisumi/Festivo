using CloudNative.CloudEvents;
using Shared.Messaging;

namespace NotificationService.Messaging;

public static class NotificationDescriptionFactory
{
    public static string Create(CloudEvent cloudEvent)
    {
        return cloudEvent.Type switch
        {
            // Ticket lifecycle
            EventTypes.TicketPurchasedV1 =>
                "Ticket was successfully purchased and registered in the system.",

            EventTypes.TicketRefundedV1 =>
                "Ticket was refunded after a failed process.",

            // Access control
            EventTypes.EntryGrantedV1 =>
                "Entry was granted after successful ticket validation at the gate.",

            EventTypes.EntryDeniedV1 =>
                "Entry was denied during gate validation.",

            // Exit 
            EventTypes.ExitGrantedV1 =>
                "Exit was granted and ticket state was updated.",

            EventTypes.ExitDeniedV1 =>
                "Exit was denied during gate validation.",

            // Crowd monitoring
            EventTypes.OccupancyUpdatedV1 =>
                "Occupancy state for a stage was updated based on entry or exit events.",

            // Saga orchestration
            EventTypes.SagaStartedV1 =>
                "Saga started to coordinate entry validation.",

            EventTypes.SagaStepCompletedV1 =>
                "Saga step completed.",

            EventTypes.SagaCompensatedV1 =>
                "Saga compensation executed.",

            EventTypes.SagaCompletedV1 =>
                "Saga completed successfully.",

            EventTypes.SagaFailedV1 =>
                "Saga failed and could not complete.",
            
            EventTypes.EntryRequestedV1 =>
                "Entry request received at gate.",

            _ =>
                "System event processed."
        };
    }
}
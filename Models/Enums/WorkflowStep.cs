namespace WEBABDMM2API.Models.Enums;

/// <summary>
/// Tracks the current step of the LinkAndShareDocument workflow.
/// </summary>
public enum WorkflowStep
{
    Initiated = 0,
    LinkTokenRequested = 1,
    LinkTokenReceived = 2,
    CareContextLinkRequested = 3,
    CareContextLinked = 4,
    NotifyCareContextRequested = 5,
    NotifyCareContextConfirmed = 6,
    SmsNotificationRequested = 7,
    SmsNotificationConfirmed = 8,
    Completed = 9,
    Failed = 99
}

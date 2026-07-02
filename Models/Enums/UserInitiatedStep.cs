namespace WEBABDMM2API.Models.Enums;

/// <summary>
/// Overall status of a workflow transaction.
/// </summary>
/// <summary>
/// Current processing step of User Initiated Linking workflow.
/// </summary>
public enum UserInitiatedStep
{
    DiscoveryRequested = 0,
    DiscoveryCompleted = 1,
    LinkInitRequested = 2,
    LinkInitCompleted = 3,
    LinkConfirmRequested = 4,
    LinkCompleted = 5,
    Failed = 6
}

using WEBABDMM2API.Models.Request;
using WEBABDMM2API.Models.Response;

namespace WEBABDMM2API.Services.Interfaces;

/// <summary>
/// Orchestrator service for the LinkAndShareDocument workflow.
/// Implements the state machine pattern for ABDM's async callback-driven flow.
/// </summary>
public interface ILinkAndShareDocumentService
{
    /// <summary>
    /// Initiates the full link-and-share workflow:
    /// 1. Check for existing link token → skip generation if valid
    /// 2. Request link token from ABDM (async callback)
    /// 3. Link care context using token
    /// 4. Notify care context update
    /// 5. Send SMS notification
    /// Returns transaction ID for tracking.
    /// </summary>
    // Task<ApiResponse<string>> InitiateWorkflowAsync(LinkAndShareDocumentRequest request); // commented by Dhananjay 20260516 

    /// <summary>
    /// Handles link token callback from ABDM and advances workflow.
    /// </summary>
    Task ProcessLinkTokenCallbackAsync(LinkTokenCallbackResponse response);

    /// <summary>
    /// Handles care context link callback from ABDM and advances workflow.
    /// </summary>
    Task ProcessCareContextCallbackAsync(CareContextCallbackResponse response);

    /// <summary>
    /// Handles care context notify callback from ABDM.
    /// </summary>
    Task ProcessNotifyCareContextCallbackAsync(NotifyCareContextCallbackResponse response);

    /// <summary>
    /// Handles SMS notification callback from ABDM.
    /// </summary>
    Task ProcessSmsNotificationCallbackAsync(SmsNotificationCallbackResponse response);
}

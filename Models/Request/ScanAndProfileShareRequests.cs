using System.ComponentModel.DataAnnotations;

namespace WEBABDMM2API.Models.Request;

/// <summary>
/// Profile share request for scanning and sharing patient profiles.
/// </summary>
public sealed class ProfileShareRequest
{
    [Required]
    public string RequestId { get; set; } = Guid.NewGuid().ToString();

    [Required]
    public string Timestamp { get; set; } = DateTimeOffset.UtcNow.ToString("o");

    public PatientProfile? Profile { get; set; }
}

public sealed class PatientProfile
{
    public string HipCode { get; set; } = string.Empty;
    public PatientDemographics? Patient { get; set; }
}

public sealed class PatientDemographics
{
    public string AbhaAddress { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Gender { get; set; } = string.Empty;
    public string DateOfBirth { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public PatientAddress? Address { get; set; }
}

public sealed class PatientAddress
{
    public string Line { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string PinCode { get; set; } = string.Empty;
}

/// <summary>
/// Profile on-share request (acknowledgement).
/// </summary>
public sealed class ProfileOnShareRequest
{
    [Required]
    public string RequestId { get; set; } = Guid.NewGuid().ToString();

    [Required]
    public string Timestamp { get; set; } = DateTimeOffset.UtcNow.ToString("o");

    public ProfileAcknowledgement? Acknowledgement { get; set; }
}

public sealed class ProfileAcknowledgement
{
    public string Status { get; set; } = string.Empty;
    public string AbhaAddress { get; set; } = string.Empty;
}

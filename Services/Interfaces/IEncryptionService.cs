using WEBABDMM2API.Models.Request;

namespace WEBABDMM2API.Services.Interfaces
{
    public interface IEncryptionService
    {
        Task<string> EncryptAsync(
            string payload,
            KeyMaterial keyMaterial);
    }
}
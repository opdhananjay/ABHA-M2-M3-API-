using WEBABDMM2API.Models.Entities;

namespace WEBABDMM2API.Data.Repositories.Interfaces
{
    public interface IConsentGrantRepository
    {
        Task<long> InsertConsentGrantAsync(ConsentGrantEntity entity);
        Task<ConsentGrantEntity?> GetConsentGrantByConsentIdAsync(string consentId);
        Task UpdateConsentGrantAsync(ConsentGrantEntity entity);
    }
}

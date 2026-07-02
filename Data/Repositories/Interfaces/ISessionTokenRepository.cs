using WEBABDMM2API.Models.Entities;

namespace WEBABDMM2API.Data.Repositories.Interfaces;

/// <summary>
/// Repository for persisting and retrieving ABDM session tokens.
/// </summary>
public interface ISessionTokenRepository
{
    Task<SessionTokenEntity?> GetLatestActiveTokenAsync();
    Task<long> InsertTokenAsync(SessionTokenEntity entity);
    Task<bool> DeactivateAllTokensAsync();
}

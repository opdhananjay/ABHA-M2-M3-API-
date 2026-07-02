using WEBABDMM2API.Models.Entities;

namespace WEBABDMM2API.Data.Repositories.Interfaces;

/// <summary>
/// Repository for persisting and retrieving OpenID configuration.
/// </summary>
public interface IOpenIdConfigurationRepository
{
    Task<OpenIdConfigurationEntity?> GetLatestActiveAsync();
    Task<long> InsertAsync(OpenIdConfigurationEntity entity);
    Task<bool> DeactivateAllAsync();
}

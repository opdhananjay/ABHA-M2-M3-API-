using WEBABDMM2API.Models.Entities;

namespace WEBABDMM2API.Data.Repositories.Interfaces;

/// <summary>
/// Repository for persisting and retrieving Keycloak certificates.
/// </summary>
public interface IKeycloakCertificateRepository
{
    Task<KeycloakCertificateEntity?> GetLatestActiveAsync();
    Task<long> InsertAsync(KeycloakCertificateEntity entity);
    Task<bool> DeactivateAllAsync();
}

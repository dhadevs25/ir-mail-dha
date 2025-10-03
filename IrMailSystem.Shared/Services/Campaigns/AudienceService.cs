using IrMailSystem.Shared.Repositories;

namespace IrMailSystem.Shared.Services.Campaigns;

public interface IAudienceService
{
    Task<(List<string> Emails, int Total)> BuildAsync(int recipientConfigId, bool validOnly, int? groupId, int take, CancellationToken ct);
}
public class AudienceService : IAudienceService
{
    private readonly IImportedClientRepository _importedRepo;
    private readonly IClientConfigRepository _clientConfigRepo;

    public AudienceService(IImportedClientRepository importedRepo, IClientConfigRepository clientConfigRepo)
    {
        _importedRepo = importedRepo;
        _clientConfigRepo = clientConfigRepo;
    }

    public async Task<(List<string> Emails, int Total)> BuildAsync(int recipientConfigId, bool validOnly, int? groupId, int take, CancellationToken ct)
    {
        // Simple implementation: read imported clients for the config and return emails
        var clients = await _importedRepo.GetAllAsync(c => c.RecipientConfigId == recipientConfigId);
        var emails = clients.Select(c => (c.Email ?? string.Empty).Trim().ToLowerInvariant())
            .Where(e => !string.IsNullOrWhiteSpace(e))
            .Distinct()
            .Take(take)
            .ToList();
        return (emails, emails.Count);
    }
}

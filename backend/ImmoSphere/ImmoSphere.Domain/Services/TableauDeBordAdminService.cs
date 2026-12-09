using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

/// <summary>Assemble le tableau de bord administrateur : compteurs, demandes à traiter et signalements récents.</summary>
public sealed class TableauDeBordAdminService : ITableauDeBordAdminService
{
    private readonly IAdminAccesService _accesService;
    private readonly IDemandesProRepository _demandesRepository;
    private readonly ITableauDeBordAdminRepository _repository;

    public TableauDeBordAdminService(
        IAdminAccesService accesService,
        IDemandesProRepository demandesRepository,
        ITableauDeBordAdminRepository repository)
    {
        _accesService = accesService;
        _demandesRepository = demandesRepository;
        _repository = repository;
    }

    public async Task<TableauDeBordAdmin> GetAsync(string currentIdentityUserId, CancellationToken cancellationToken = default)
    {
        await _accesService.ExigerAccesAsync(currentIdentityUserId, cancellationToken);

        var compteurs = await LireCompteursAsync(cancellationToken);
        var demandes = await _demandesRepository.ListRecentesEnAttenteAsync(
            ReglesDemandesPro.NombreDemandesRecentes, cancellationToken);
        var signalements = await _repository.ListSignalementsRecentsAsync(
            ReglesTableauDeBordAdmin.NombreSignalementsRecents, cancellationToken);

        return new TableauDeBordAdmin(compteurs, demandes, signalements);
    }

    public async Task<CompteursAdmin> GetCompteursAsync(string currentIdentityUserId, CancellationToken cancellationToken = default)
    {
        await _accesService.ExigerAccesAsync(currentIdentityUserId, cancellationToken);
        return await LireCompteursAsync(cancellationToken);
    }

    private async Task<CompteursAdmin> LireCompteursAsync(CancellationToken cancellationToken)
    {
        var moderation = await _repository.GetCompteursModerationAsync(cancellationToken);
        int demandesPro = await _demandesRepository.CountEnAttenteAsync(cancellationToken);
        return moderation with { DemandesPro = demandesPro };
    }
}

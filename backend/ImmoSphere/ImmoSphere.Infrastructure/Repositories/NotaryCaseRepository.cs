using System.Globalization;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Core.Notaries;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

public class NotaryCaseRepository : INotaryCaseRepository
{
    private readonly ApplicationDbContext _context;
    private readonly string _webRoot;
    private readonly ConfigurationAnnonces _configuration;

    public NotaryCaseRepository(ApplicationDbContext context, IWebHostEnvironment environment,
        ConfigurationAnnonces configuration)
    {
        _context = context;
        _webRoot = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
        _configuration = configuration;
    }

    private async Task<int> GetVerifiedNotaryIdAsync(string identityUserId)
    {
        var id = await _context.Notaries.AsNoTracking()
            .Where(n => n.User.IdentityUserId == identityUserId && n.IsVerified
                && _context.UserRoles.Any(ur => ur.UserId == identityUserId
                    && _context.Roles.Any(r => r.Id == ur.RoleId && r.Name == RoleNames.Notaire)))
            .Select(n => (int?)n.UserId).SingleOrDefaultAsync();
        return id ?? throw new UnauthorizedAccessException("Aucun profil notaire vérifié associé à ce compte.");
    }

    private IQueryable<NotaryAssociationEntity> AcceptedCases(int notaryId) =>
        _context.NotaryAssociations.AsNoTracking()
            .Where(r => r.NotaryId == notaryId && r.StatusId == NotaryAssociationStatuses.Accepted);

    public async Task<IReadOnlyList<NotaryCase>> GetCasesAsync(string identityUserId,
        string? clientId = null, Guid? caseId = null)
    {
        var notaryId = await GetVerifiedNotaryIdAsync(identityUserId);
        var query = AcceptedCases(notaryId);
        if (clientId is not null) query = query.Where(r => r.Utilisateur.IdentityUserId == clientId);
        if (caseId.HasValue) query = query.Where(r => r.Id == caseId.Value);
        var rows = await query
            .Include(r => r.Utilisateur).ThenInclude(u => u.IdentityUser)
            .Include(r => r.Notary).ThenInclude(n => n.User).ThenInclude(u => u.IdentityUser)
            .Include(r => r.Bien).ThenInclude(b => b.Annonceur).ThenInclude(u => u.IdentityUser)
            .Include(r => r.Bien).ThenInclude(b => b.Annonceur).ThenInclude(u => u.Agence)
            .Include(r => r.Bien).ThenInclude(b => b.TypeBien)
            .Include(r => r.Bien).ThenInclude(b => b.TypeTransaction)
            .Include(r => r.Bien).ThenInclude(b => b.PebBien)
            .Include(r => r.Bien).ThenInclude(b => b.Etat)
            .Include(r => r.Bien).ThenInclude(b => b.EtatVente)
            .Include(r => r.Bien).ThenInclude(b => b.Images)
            .OrderByDescending(r => r.SubmittedAtUtc).ThenBy(r => r.Id)
            .ToListAsync();
        return rows.Select(ToCase).ToList();
    }

    public async Task<int> CountPendingRequestsAsync(string identityUserId)
    {
        var notaryId = await GetVerifiedNotaryIdAsync(identityUserId);
        return await _context.NotaryAssociations.CountAsync(r => r.NotaryId == notaryId
            && r.StatusId == NotaryAssociationStatuses.Pending);
    }

    private NotaryCase ToCase(NotaryAssociationEntity row)
    {
        var b = row.Bien;
        var seller = b.Annonceur;
        var agency = seller?.Agence;
        var images = b.Images.OrderBy(x => x.Ordre).ThenBy(x => x.Id).Select(x => x.Chemin).ToList();
        var equipment = new List<string>();
        if (b.AGarage == true) equipment.Add("Garage");
        if (b.AParking == true) equipment.Add("Parking");
        if (b.AJardin == true) equipment.Add("Jardin");
        if (b.ATerrasse == true) equipment.Add("Terrasse");
        if (b.ABalcon == true) equipment.Add("Balcon");
        if (b.ACave == true) equipment.Add("Cave");
        if (b.AGrenier == true) equipment.Add("Grenier");
        if (b.AAscenseur == true) equipment.Add("Ascenseur");
        if (b.APiscine == true) equipment.Add("Piscine");
        if (b.ACheminee == true) equipment.Add("Cheminée");
        var id = b.Id.ToString(CultureInfo.InvariantCulture);
        var property = new NotaryCaseProperty(b.Id, string.IsNullOrWhiteSpace(b.Titre) ? $"Bien #{id}" : b.Titre,
            b.Localite, b.CodePostal, Address(b.Rue, b.Numero, b.Boite, b.CodePostal, b.Localite),
            images.FirstOrDefault(), images.Skip(1).FirstOrDefault(), b.Prix, b.PebBien?.Libelle, b.Etage,
            b.TypeBien.Libelle, b.TypeTransaction.Libelle, b.Etat?.Libelle, b.EtatVente?.Libelle, b.Description,
            b.SurfaceHab, b.NbChambres, b.NbSdb, b.NbToilettes, b.NbEtage, b.SurfaceTerrasse, b.AnneeConstr,
            b.AParking, b.AGarage, equipment, b.StatutPublication == StatutAnnonce.Publiee ? id : null);
        var file = FindPeb(b.Id, b.CheminPeb);
        IReadOnlyList<NotaryCaseDocument> documents = file is null ? [] :
            [new("peb", "Certificat PEB.pdf", "energy", "application/pdf", file.Length)];
        // Quand une agence publie le bien, l'annonceur est son agent et non le propriétaire.
        return new NotaryCase(row.Id, row.SubmittedAtUtc, Contact(row.Utilisateur),
            seller is null || agency is not null ? null : Contact(seller), Contact(row.Notary.User), property,
            agency is null ? null : new NotaryCaseAgency(agency.Id.ToString(CultureInfo.InvariantCulture), agency.Nom,
                agency.Logo, Contact(seller!).Name, agency.Mail ?? seller!.IdentityUser.Email,
                agency.NumeroTel ?? seller!.Telephone ?? seller.IdentityUser.PhoneNumber, agency.NumeroIpi,
                Address(agency.Rue, agency.Numero, null, agency.CodePostal, agency.Localite)), documents);
    }

    private static NotaryCaseContact Contact(UtilisateurEntity user) => new(user.IdentityUserId,
        user.Prenom, user.Nom, user.PhotoProfil, user.IdentityUser.Email,
        user.Telephone ?? user.IdentityUser.PhoneNumber);

    private static string? Address(params string?[] parts)
    {
        var address = string.Join(" ", parts.Where(p => !string.IsNullOrWhiteSpace(p)));
        return address.Length == 0 ? null : address;
    }

    private FileInfo? FindPeb(int bienId, string? storedPath)
    {
        if (string.IsNullOrWhiteSpace(storedPath)) return null;
        var root = Path.GetFullPath(Path.Combine(_webRoot, _configuration.RepertoirePeb.Trim('/', '\\'),
            bienId.ToString(CultureInfo.InvariantCulture)));
        var filename = Path.GetFileName(storedPath);
        if (!Guid.TryParseExact(Path.GetFileNameWithoutExtension(filename), "N", out _) ||
            !string.Equals(Path.GetExtension(filename), ".pdf", StringComparison.OrdinalIgnoreCase)) return null;
        var expected = $"/{_configuration.RepertoirePeb.Trim('/', '\\').Replace('\\', '/')}/{bienId}/{filename}";
        if (!string.Equals(storedPath, expected, StringComparison.Ordinal)) return null;
        var file = new FileInfo(Path.Combine(root, filename));
        return file.Exists && file.Length <= _configuration.TaillePebMaximumOctets ? file : null;
    }

    public async Task<NotaryCaseFile> GetDocumentAsync(string identityUserId, Guid caseId, string documentId)
    {
        var notaryId = await GetVerifiedNotaryIdAsync(identityUserId);
        var row = await AcceptedCases(notaryId).Where(r => r.Id == caseId)
            .Select(r => new { r.BienId, r.Bien.CheminPeb }).SingleOrDefaultAsync();
        if (row is null) throw new KeyNotFoundException("Dossier introuvable.");
        var file = documentId == "peb" ? FindPeb(row.BienId, row.CheminPeb) : null;
        if (file is null) throw new KeyNotFoundException("Document introuvable.");
        return new NotaryCaseFile("Certificat PEB.pdf", await File.ReadAllBytesAsync(file.FullName));
    }
}

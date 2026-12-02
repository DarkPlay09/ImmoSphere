namespace ImmoSphere.Domain.Core.Avis;

/// <summary>
/// Vendeur d'un bien publié : l'utilisateur qui a publié l'annonce (<c>bien.id_utilisateur_publication</c>).
/// <see cref="VendeurId"/> vaut <c>null</c> si l'annonce n'a pas d'annonceur renseigné.
/// </summary>
public record VendeurBien(int? VendeurId);

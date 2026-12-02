/**
 * Contrat de `GET /api/mes-achats-avis` (UC13), identique à `AchatAvisDto` côté back :
 * un bien acheté par l'utilisateur connecté et l'avis qu'il a publié sur le vendeur.
 */
export interface AchatAvis {
  venteId: number;
  /** Date ISO 8601 en UTC de la vente. */
  purchasedAt: string;
  bien: BienAchat;
  /** « Prénom + initiale du nom » du vendeur. */
  sellerName: string;
  /** `null` tant que l'utilisateur n'a pas publié d'avis pour cette vente. */
  review: AvisVente | null;
}

/** Ce que la vignette affiche du bien acheté. */
export interface BienAchat {
  id: number;
  title: string;
  city: string | null;
  imageUrl: string | null;
}

/** Avis publié ; aussi la réponse de `POST /api/ventes/{venteId}/avis`. */
export interface AvisVente {
  id: number;
  /** Nombre entier d'étoiles, de 1 à 5. */
  rating: number;
  /** Texte brut de l'utilisateur, affiché tel quel. */
  comment: string;
  /** Date ISO 8601 en UTC. */
  publishedAt: string;
}

/** Achat dont l'avis est publié. */
export type AchatAvecAvis = AchatAvis & { review: AvisVente };

/** Corps de `POST /api/ventes/{venteId}/avis`. */
export interface PublierAvisRequest {
  rating: number;
  comment: string;
}

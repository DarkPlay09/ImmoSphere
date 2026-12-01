import { AchatAvis, AvisVente } from '../models/achat-avis.model';

/** Fabrique de données de test : un achat sans avis, modifiable champ par champ. */
export function buildAchat(venteId: number, overrides: Partial<AchatAvis> = {}): AchatAvis {
  return {
    venteId,
    purchasedAt: '2026-06-15T10:00:00Z',
    bien: { id: venteId * 10, title: `Bien ${venteId}`, city: 'Liège', imageUrl: '/images/properties/demo/maison.png' },
    sellerName: 'Léa M.',
    review: null,
    ...overrides,
  };
}

export function buildAvis(overrides: Partial<AvisVente> = {}): AvisVente {
  return {
    id: 5,
    rating: 4,
    comment: 'Vendeur réactif.',
    publishedAt: '2026-09-12T09:30:00Z',
    ...overrides,
  };
}

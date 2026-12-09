import type { PropertyAdvertiser } from '../models/property-advertiser.model';

// ==========================================
// DONNÉES FOURNIES PAR L'API
// ==========================================

interface PropertyAdvertiserSource {
  readonly nom?: string | null;

  readonly agenceId?: number | null;

  readonly nomAgence?: string | null;
}

// ==========================================
// CONVERSION DE L'ANNONCEUR
// ==========================================

export function mapPropertyAdvertiser(
  seller: PropertyAdvertiserSource | null | undefined,
): PropertyAdvertiser | null {
  if (!seller) {
    return null;
  }

  const agencyId = seller.agenceId;

  const agencyName = seller.nomAgence?.trim() || null;

  if (typeof agencyId === 'number' && Number.isSafeInteger(agencyId) && agencyId > 0) {
    return {
      kind: 'agency',

      name: agencyName,

      agencyId,
    };
  }

  if (agencyId === null && !agencyName) {
    return {
      kind: 'private',

      name: seller.nom?.trim() || null,

      agencyId: null,
    };
  }

  return null;
}

export type CommercialStatus = 'Disponible' | 'Sous option' | 'Vendu' | 'Loué';

export const COMMERCIAL_STATUS_KEYS: Record<CommercialStatus, string> = {
  Disponible: 'available',
  'Sous option': 'underOffer',
  Vendu: 'sold',
  Loué: 'rented',
};

export function getCommercialStatusLabelKey(status: CommercialStatus | null | undefined): string {
  const key = status ? (COMMERCIAL_STATUS_KEYS[status] ?? 'unknown') : 'unknown';

  return `propertyCommercialStatus.states.${key}`;
}

export function getCommercialStatusTone(
  status: CommercialStatus | null | undefined,
): 'success' | 'warning' | 'neutral' {
  switch (status) {
    case 'Disponible':
      return 'success';

    case 'Sous option':
      return 'warning';

    default:
      return 'neutral';
  }
}

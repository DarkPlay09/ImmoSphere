export type CommercialStatus = 'Disponible' | 'Sous option' | 'Vendu' | 'Loué';

export interface CommercialStatusResponse {
  bienId: number;
  titreBien: string;
  typeTransaction: string | null;
  etatActuel: CommercialStatus | null;
  dateFinOption: string | null;
  modifieLeUtc: string | null;
  etatsAutorises: CommercialStatus[];
  nombreRendezVousAVenir: number;
}

export interface ChangeCommercialStatusRequest {
  nouvelEtat: CommercialStatus;
  dateFinOption: string | null;
}

export interface ChangeCommercialStatusResponse {
  bien: CommercialStatusResponse;
  nombreRendezVousAnnules: number;
  nombreDisponibilitesSupprimees: number;
}

export const COMMERCIAL_STATUS_KEYS: Record<CommercialStatus, string> = {
  Disponible: 'available',
  'Sous option': 'underOffer',
  Vendu: 'sold',
  Loué: 'rented',
};

export function getCommercialStatusLabelKey(status: CommercialStatus | null): string {
  const key = status ? (COMMERCIAL_STATUS_KEYS[status] ?? 'unknown') : 'unknown';

  return `propertyCommercialStatus.states.${key}`;
}

export function getCommercialStatusTone(
  status: CommercialStatus | null,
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

export interface MyCommercialProperty {
  id: number;
  titre: string;
  prix: number | null;
  localite: string | null;
  typeTransaction: string;
  statutPublication: 'Publiee' | 'Retiree';
  etatCommercial: CommercialStatus | null;
  dateFinOption: string | null;
}

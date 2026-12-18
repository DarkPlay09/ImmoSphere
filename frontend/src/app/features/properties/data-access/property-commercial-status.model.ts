import type { CommercialStatus } from '../../../shared/properties/models/commercial-status.model';

export type { CommercialStatus } from '../../../shared/properties/models/commercial-status.model';

export {
  COMMERCIAL_STATUS_KEYS,
  getCommercialStatusLabelKey,
  getCommercialStatusTone,
} from '../../../shared/properties/models/commercial-status.model';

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

export interface MyCommercialProperty {
  id: number;
  titre: string;
  prix: number | null;
  localite: string | null;
  typeTransaction: string;
  statutPublication: 'Brouillon' | 'Publiee' | 'Retiree' | 'RetireeParModeration';
  etatCommercial: CommercialStatus | null;
  dateFinOption: string | null;
  imagePrincipale: string | null;
}

export type AdminAdvertiserType = 'particulier' | 'agence';

export type AdminListingStateFilter =
  | 'tous'
  | 'publiee'
  | 'brouillon'
  | 'sous_option'
  | 'vendu'
  | 'loue'
  | 'archive'
  | 'retiree';

export type AdminListingReportFilter = 'tous' | 'signalees' | 'non_signalees';

export interface AdminAgencyOption {
  readonly id: number;
  readonly nom: string;
}

export interface AdminListingSummary {
  readonly bienId: number;
  readonly reference: string;
  readonly titre: string;
  readonly localite: string | null;
  readonly codePostal: string | null;
  readonly imageUrl: string | null;
  readonly prix: number | null;
  readonly annonceurNom: string;
  readonly agenceId: number | null;
  readonly agenceNom: string | null;
  readonly typeAnnonceur: AdminAdvertiserType;
  readonly etat: string;
  readonly datePublicationUtc: string | null;
  readonly nombreSignalements: number;
}

export interface AdminListingsPage {
  readonly items: readonly AdminListingSummary[];
  readonly totalCount: number;
  readonly page: number;
  readonly pageSize: number;
  readonly totalPages: number;
  readonly agences: readonly AdminAgencyOption[];
}

export interface AdminListingsFilters {
  readonly query: string;
  readonly etat: AdminListingStateFilter;
  readonly agenceId: number | null;
  readonly signalement: AdminListingReportFilter;
  readonly page: number;
  readonly pageSize: number;
}

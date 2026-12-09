export interface AdminAccessProfile {
  readonly id: number;
  readonly prenom: string;
  readonly nom: string;
  readonly email: string;
}

export type AdminAccountStatus = 'active' | 'pending';

export interface AdminAccount {
  readonly id: number;
  readonly prenom: string;
  readonly nom: string;
  readonly email: string;
  readonly dateAttribution: string | null;
  readonly statut: AdminAccountStatus;
  readonly estUtilisateurCourant: boolean;
}

export interface AdminAccountsPage {
  readonly items: readonly AdminAccount[];
  readonly totalCount: number;
  readonly page: number;
  readonly pageSize: number;
  readonly totalPages: number;
}

export type AdminIneligibilityReason = 'ADMIN_ALREADY_EXISTS' | 'ACCOUNT_ALREADY_HAS_ROLE';

export interface AdminCandidate {
  readonly id: number;
  readonly prenom: string;
  readonly nom: string;
  readonly email: string;
  readonly rolePrincipal: string | null;
  readonly estDejaAdministrateur: boolean;
  readonly estEligible: boolean;
  readonly raisonIneligibilite: AdminIneligibilityReason | null;
}

export interface AdminListFilters {
  readonly query: string;
  readonly page: number;
  readonly pageSize: number;
}

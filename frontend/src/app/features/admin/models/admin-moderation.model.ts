export type ModerationPriority = 'normale' | 'haute';

export type AdminUserAccountType =
  | 'client'
  | 'proprietaire'
  | 'agent'
  | 'notaire'
  | 'administrateur';

export type AdminUserAccountStatus =
  | 'actif'
  | 'suspendu_temporairement'
  | 'suspendu_definitivement';

export type AdminUserStatusFilter = 'tous' | 'actifs' | 'suspendus';
export type AdminUserReportsFilter = 'tous' | 'signales' | 'haute_priorite' | 'aucun';
export type AdminUserTypeFilter = 'tous' | AdminUserAccountType;
export type AdminUserSort = 'recents' | 'anciens' | 'signalements' | 'nom';
export type SuspensionTypeCode = 'TEMPORAIRE' | 'DEFINITIVE';

export interface ModerationDecision {
  readonly motif: string;
  readonly dateTraitementUtc: string;
}

export interface ModerationReportItem {
  readonly id: number;
  readonly motif: string;
  readonly commentaire: string | null;
  readonly dateSignalementUtc: string;
  readonly statut: string;
}

export interface UserSuspensionActive {
  readonly id: number;
  readonly type: SuspensionTypeCode;
  readonly motif: string;
  readonly dateDebutUtc: string;
  readonly dateFinUtc: string | null;
}

export interface UserSuspensionHistory {
  readonly id: number;
  readonly type: SuspensionTypeCode;
  readonly motif: string;
  readonly dateDebutUtc: string;
  readonly dateFinUtc: string | null;
  readonly dateLeveeUtc: string | null;
}

export interface UserWarningItem {
  readonly id: number;
  readonly message: string;
  readonly dateEnvoiUtc: string;
}

export interface AdminUserSummary {
  readonly id: number;
  readonly prenom: string;
  readonly nom: string;
  readonly email: string;
  readonly typeCompte: AdminUserAccountType;
  readonly estVerifie: boolean;
  readonly statutCompte: AdminUserAccountStatus;
  readonly dateFinSuspensionUtc: string | null;
  readonly nombreSignalementsEnAttente: number;
  readonly nombreSignalementsTotal: number;
  readonly priorite: ModerationPriority;
  readonly dateInscriptionUtc: string | null;
}

export interface AdminUsersCounters {
  readonly total: number;
  readonly actifs: number;
  readonly suspendus: number;
  readonly signalesEnAttente: number;
}

export interface AdminUsersPage {
  readonly items: readonly AdminUserSummary[];
  readonly totalCount: number;
  readonly page: number;
  readonly pageSize: number;
  readonly totalPages: number;
  readonly compteurs: AdminUsersCounters;
}

export interface AdminUserDetail {
  readonly id: number;
  readonly prenom: string;
  readonly nom: string;
  readonly email: string;
  readonly telephone: string | null;
  readonly typeCompte: AdminUserAccountType;
  readonly roles: readonly string[];
  readonly estAdministrateur: boolean;
  readonly peutModerer: boolean;
  readonly estVerifie: boolean;
  readonly agenceNom: string | null;
  readonly dateInscriptionUtc: string | null;
  readonly statutCompte: AdminUserAccountStatus;
  readonly suspensionActive: UserSuspensionActive | null;
  readonly signalements: readonly ModerationReportItem[];
  readonly avertissements: readonly UserWarningItem[];
  readonly historiqueSuspensions: readonly UserSuspensionHistory[];
}

export interface AdminUsersFilters {
  readonly query: string;
  readonly statut: AdminUserStatusFilter;
  readonly signalements: AdminUserReportsFilter;
  readonly typeCompte: AdminUserTypeFilter;
  readonly tri: AdminUserSort;
  readonly page: number;
  readonly pageSize: number;
}

export interface SuspendUserPayload {
  readonly type: SuspensionTypeCode;
  readonly dureeJours: number | null;
  readonly motif: string;
}

export type ReportedListingStatus = 'a_examiner' | 'retiree';
export type ReportedListingTab = 'a_examiner' | 'retirees';
export type AdvertiserKind = 'agence' | 'particulier';

export interface ReportedListingSummary {
  readonly bienId: number;
  readonly reference: string;
  readonly titre: string;
  readonly localite: string | null;
  readonly codePostal: string | null;
  readonly imageUrl: string | null;
  readonly prix: number | null;
  readonly annonceurNom: string;
  readonly typeAnnonceur: AdvertiserKind;
  readonly motifPrincipal: string;
  readonly nombreSignalements: number;
  readonly priorite: ModerationPriority;
  readonly dernierSignalementUtc: string;
  readonly statut: ReportedListingStatus;
  readonly decision: ModerationDecision | null;
}

export interface ReportedListingsCounters {
  readonly aExaminer: number;
  readonly retirees: number;
}

export interface ReportedListingsPage {
  readonly items: readonly ReportedListingSummary[];
  readonly totalCount: number;
  readonly page: number;
  readonly pageSize: number;
  readonly totalPages: number;
  readonly compteurs: ReportedListingsCounters;
}

export interface ReportedListingDetail {
  readonly bienId: number;
  readonly reference: string;
  readonly titre: string;
  readonly description: string | null;
  readonly localite: string | null;
  readonly codePostal: string | null;
  readonly typeBien: string | null;
  readonly typeTransaction: string | null;
  readonly prix: number | null;
  readonly imageUrl: string | null;
  readonly annonceurNom: string;
  readonly annonceurEmail: string;
  readonly typeAnnonceur: AdvertiserKind;
  readonly statut: ReportedListingStatus;
  readonly nombreSignalements: number;
  readonly priorite: ModerationPriority;
  readonly decision: ModerationDecision | null;
  readonly signalements: readonly ModerationReportItem[];
}

export interface ReportedListingsFilters {
  readonly query: string;
  readonly statut: ReportedListingTab;
  readonly page: number;
  readonly pageSize: number;
}

export type ReportedReviewStatus = 'a_examiner' | 'supprime';
export type ReportedReviewTab = 'a_examiner' | 'supprimes';
export type EvaluatedProfileKind = 'agence' | 'notaire' | 'agent' | 'particulier';

export interface ReportedReviewSummary {
  readonly avisId: number;
  readonly reference: string;
  readonly auteurPrenom: string;
  readonly auteurNom: string;
  readonly auteurRole: string;
  readonly estAcheteurVerifie: boolean;
  readonly profilEvalueNom: string;
  readonly profilEvalueType: EvaluatedProfileKind;
  readonly note: number;
  readonly commentaire: string | null;
  readonly datePublicationUtc: string;
  readonly motifPrincipal: string;
  readonly nombreSignalements: number;
  readonly priorite: ModerationPriority;
  readonly dernierSignalementUtc: string;
  readonly statut: ReportedReviewStatus;
  readonly decision: ModerationDecision | null;
}

export interface ReportedReviewsCounters {
  readonly aExaminer: number;
  readonly supprimes: number;
}

export interface ReportedReviewsPage {
  readonly items: readonly ReportedReviewSummary[];
  readonly totalCount: number;
  readonly page: number;
  readonly pageSize: number;
  readonly totalPages: number;
  readonly compteurs: ReportedReviewsCounters;
}

export interface ReportedReviewDetail {
  readonly avisId: number;
  readonly reference: string;
  readonly auteurPrenom: string;
  readonly auteurNom: string;
  readonly auteurEmail: string | null;
  readonly auteurRole: string;
  readonly estAcheteurVerifie: boolean;
  readonly profilEvalueNom: string;
  readonly profilEvalueType: EvaluatedProfileKind;
  readonly note: number;
  readonly commentaire: string | null;
  readonly datePublicationUtc: string;
  readonly statut: ReportedReviewStatus;
  readonly nombreSignalements: number;
  readonly priorite: ModerationPriority;
  readonly decision: ModerationDecision | null;
  readonly signalements: readonly ModerationReportItem[];
}

export interface ReportedReviewsFilters {
  readonly query: string;
  readonly statut: ReportedReviewTab;
  readonly page: number;
  readonly pageSize: number;
}

export interface DeleteReviewResult {
  readonly avisId: number;
  readonly decision: ModerationDecision;
  readonly nouvelleNoteMoyenne: number | null;
  readonly nouveauNombreAvis: number;
}

import type { LanguageCode } from '../../../core/i18n/language.model';
import type { ModerationPriority } from './admin-moderation.model';

// ==========================================
// DEMANDES PROFESSIONNELLES (UC 39)
// ==========================================

export type ProRequestType = 'agence' | 'notaire';
export type ProRequestStatus = 'en_attente' | 'acceptee' | 'refusee';
export type ProRequestTab = 'toutes' | 'en_attente' | 'acceptees' | 'refusees';

export interface ProRequestSummary {
  readonly type: ProRequestType;
  readonly reference: string;
  readonly demandeurPrenom: string;
  readonly demandeurNom: string;
  readonly entiteNom: string;
  readonly localite: string | null;
  readonly codePostal: string | null;
  readonly dateDemandeUtc: string | null;
  readonly statut: ProRequestStatus;
}

export interface ProRequestCounters {
  readonly enAttente: number;
  readonly acceptees: number;
  readonly refusees: number;
}

export interface ProRequestsPage {
  readonly elements: readonly ProRequestSummary[];
  readonly total: number;
  readonly page: number;
  readonly taillePage: number;
  readonly totalPages: number;
  readonly compteurs: ProRequestCounters;
}

export interface ProRequestsFilters {
  readonly query: string;
  readonly statut: ProRequestTab;
  readonly page: number;
  readonly pageSize: number;
}

export interface ProRequestDecision {
  readonly statut: ProRequestStatus;
  readonly motif: string | null;
  readonly dateDecisionUtc: string;
}

export interface SupportingDocument {
  readonly id: number;
  readonly nomFichier: string;
  readonly typeContenu: string;
  readonly taille: number;
}

export interface ProRequestDetail {
  readonly demande: ProRequestSummary;
  readonly demandeurEmail: string | null;
  readonly demandeurTelephone: string | null;
  readonly description: string | null;
  readonly numeroBce: string | null;
  readonly justificatifs: readonly SupportingDocument[];
  readonly decision: ProRequestDecision | null;
}

// ==========================================
// FAQ (UC 38)
// ==========================================

export interface FaqText {
  readonly question: string;
  readonly reponse: string;
}

export type FaqTexts = Partial<Record<LanguageCode, FaqText>>;

export interface AdminFaqQuestion {
  readonly id: number;
  readonly categorie: string | null;
  readonly textes: FaqTexts;
}

export interface AdminFaqPage {
  readonly elements: readonly AdminFaqQuestion[];
  readonly total: number;
  readonly page: number;
  readonly taillePage: number;
  readonly totalPages: number;
  readonly categories: readonly string[];
}

export interface AdminFaqFilters {
  readonly query: string;
  readonly categorie: string;
  readonly page: number;
  readonly pageSize: number;
}

export interface AdminFaqPayload {
  readonly categorie: string | null;
  readonly textes: FaqTexts;
}

// ==========================================
// CONDITIONS D'UTILISATION (UC 36)
// ==========================================

export type TermsContents = Partial<Record<LanguageCode, string>>;

export interface TermsVersion {
  readonly id: number;
  readonly contenus: TermsContents;
  readonly dateModificationUtc: string;
  readonly datePublicationUtc: string | null;
}

export interface TermsState {
  readonly publiee: TermsVersion | null;
  readonly brouillon: TermsVersion | null;
}

// ==========================================
// TABLEAU DE BORD
// ==========================================

export interface AdminCounters {
  readonly demandesPro: number;
  readonly utilisateursSignales: number;
  readonly annoncesSignalees: number;
  readonly avisSignales: number;
}

export type RecentReportType = 'annonce' | 'avis' | 'utilisateur';

export interface RecentReport {
  readonly type: RecentReportType;
  readonly cibleId: number;
  readonly titre: string;
  readonly motif: string;
  readonly commentaire: string | null;
  readonly dateSignalementUtc: string;
  readonly nombreSignalements: number;
  readonly priorite: ModerationPriority;
}

export interface AdminDashboard {
  readonly compteurs: AdminCounters;
  readonly demandesRecentes: readonly ProRequestSummary[];
  readonly signalementsRecents: readonly RecentReport[];
}

/** Codes stables des motifs prédéfinis de signalement d'un avis, alignés sur l'API. */
export const AVIS_REPORT_REASONS = [
  'INAPPROPRIATE_LANGUAGE',
  'FALSE_INFORMATION',
  'SPAM',
  'PERSONAL_DATA',
  'OFF_TOPIC',
  'OTHER',
] as const;

export type AvisReportReason = (typeof AVIS_REPORT_REASONS)[number];

/** Longueur maximale du commentaire facultatif d'un signalement (alignée sur l'API). */
export const AVIS_REPORT_COMMENT_MAX_LENGTH = 500;

/** Corps JSON envoyé à `POST /api/avis/{avisId}/signalement` et `POST /api/gestion/agence/avis/{avisId}/signalement`. */
export interface AvisReportRequest {
  motif: AvisReportReason;
  commentaire: string | null;
}

/** Réponse renvoyée après enregistrement d'un signalement (sans identité du signaleur). */
export interface AvisReportResponse {
  id: number;
  avisId: number;
  motif: AvisReportReason;
  commentaire: string | null;
  reportedAt: string;
  status: string;
}

/** Informations minimales d'un avis affichées dans la fenêtre de signalement. */
export interface AvisReportTarget {
  id: number;
  authorName: string;
  rating: number;
  comment: string;
  publishedAt: string;
}

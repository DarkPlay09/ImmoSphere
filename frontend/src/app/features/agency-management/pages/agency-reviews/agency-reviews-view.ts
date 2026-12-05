import { HttpErrorResponse } from '@angular/common/http';

import { RatingCount } from '../../../../shared/avis/models/avis.model';
import { pluralKey } from '../../../../shared/avis/utils/avis-format';
import { DistributionRow, toDistributionRows } from '../../../../shared/avis/utils/avis-rating';
import { toLocale } from '../../../../shared/utils/format-rating';
import { getMonogram } from '../../../../shared/utils/profile-initials';
import { apiErrorCode } from '../../forms/agency-api-errors';
import { AgencyReviewSale, AgencyReviewStatusFilter } from '../../models/agency-reviews.model';

export const REVIEWS_KEYS = 'agencyManagement.reviews';
export const REPLY_DIALOG_KEYS = `${REVIEWS_KEYS}.replyDialog`;

/** Rayon du cercle de la jauge d'engagement (64 × 64 px, trait 6,2 px) et circonférence associée. */
export const GAUGE_RADIUS = 28.3;
export const GAUGE_CIRCUMFERENCE = 2 * Math.PI * GAUGE_RADIUS;

/** Onglets d'état de réponse dans la barre de contrôle (maquette 336:5004). */
export const REVIEW_STATUS_TABS: readonly { value: AgencyReviewStatusFilter; labelKey: string }[] = [
  { value: 'tous', labelKey: `${REVIEWS_KEYS}.tabs.all` },
  { value: 'sans_reponse', labelKey: `${REVIEWS_KEYS}.tabs.unanswered` },
  { value: 'avec_reponse', labelKey: `${REVIEWS_KEYS}.tabs.answered` },
];

/** Ligne de la répartition des notes, avec ses libellés traduits. */
export interface ReviewDistributionRow extends DistributionRow {
  labelKey: string;
  /** Niveau sans avis : estompé comme dans la maquette. */
  empty: boolean;
}

/** Initiales de l'auteur : deux premiers mots qui contiennent des lettres (« Marie D. » → « MD »). */
export function reviewInitials(authorName: string): string {
  return getMonogram(authorName);
}

/** Initiale unique affichée dans la pastille de l'agence (« Immo Meuse » → « I »). */
export function agencyReplyInitial(agencyName: string): string {
  const monogram = getMonogram(agencyName);
  return monogram.charAt(0) || 'A';
}

/** Clé du badge de la vente liée à l'avis (« Vente d’appartement »). */
export function saleKey(sale: AgencyReviewSale): string {
  return `${REVIEWS_KEYS}.sale.${sale.propertyType}`;
}

/** Date complète d'une réponse officielle selon la langue du site (« 28 septembre 2026 »). */
export function formatReplyDate(isoDate: string, language: string | null | undefined): string {
  const date = new Date(isoDate);
  if (Number.isNaN(date.getTime())) {
    return '';
  }

  return new Intl.DateTimeFormat(toLocale(language), {
    day: 'numeric',
    month: 'long',
    year: 'numeric',
  }).format(date);
}

/** Décalage SVG (`stroke-dashoffset`) pour la jauge circulaire selon le taux (0 à 100 %). */
export function gaugeDashOffset(rate: number): number {
  const clamped = Math.min(100, Math.max(0, rate));
  return GAUGE_CIRCUMFERENCE * (1 - clamped / 100);
}

/** Répartition de 5 à 1 étoiles, calculée comme sur la page publique des avis. */
export function distributionRows(distribution: readonly RatingCount[], reviewCount: number): ReviewDistributionRow[] {
  return toDistributionRows(distribution, reviewCount).map((row) => ({
    ...row,
    labelKey: pluralKey(`${REVIEWS_KEYS}.summary.distributionRow`, row.count),
    empty: row.count === 0,
  }));
}

/** Message de l'état vide selon la recherche et l'onglet d'état actif. */
export function emptyStateKeys(
  query: string,
  status: AgencyReviewStatusFilter = 'tous',
): { title: string; description: string } {
  if (query.trim() !== '') {
    return { title: `${REVIEWS_KEYS}.noResult.title`, description: `${REVIEWS_KEYS}.noResult.description` };
  }
  if (status === 'sans_reponse') {
    return { title: `${REVIEWS_KEYS}.noUnanswered.title`, description: `${REVIEWS_KEYS}.noUnanswered.description` };
  }
  if (status === 'avec_reponse') {
    return { title: `${REVIEWS_KEYS}.noAnswered.title`, description: `${REVIEWS_KEYS}.noAnswered.description` };
  }
  return { title: `${REVIEWS_KEYS}.empty.title`, description: `${REVIEWS_KEYS}.empty.description` };
}

/** Code d'erreur traduit lors de la publication ou de la modification d'une réponse. */
export function replyErrorKey(error: unknown): string {
  const code = apiErrorCode(error);
  if (
    code === 'AVIS_NOT_FOUND' ||
    code === 'AVIS_ALREADY_ANSWERED' ||
    code === 'AVIS_REPLY_REQUIRED' ||
    code === 'AVIS_REPLY_NOT_FOUND'
  ) {
    return `${REPLY_DIALOG_KEYS}.errors.${code}`;
  }
  if (code?.startsWith('AGENCE_')) {
    return `agencyManagement.errors.${code}`;
  }
  const offline = error instanceof HttpErrorResponse && error.status === 0;
  return `${REPLY_DIALOG_KEYS}.errors.${offline ? 'network' : 'save'}`;
}

/** Indique que l'erreur correspond à un avis supprimé ou devenu indisponible (404 `AVIS_NOT_FOUND`). */
export function isReviewUnavailableError(error: unknown): boolean {
  return apiErrorCode(error) === 'AVIS_NOT_FOUND';
}

/** Indique que l'erreur correspond à un conflit de double réponse (409 `AVIS_ALREADY_ANSWERED`). */
export function isAlreadyAnsweredError(error: unknown): boolean {
  return apiErrorCode(error) === 'AVIS_ALREADY_ANSWERED';
}

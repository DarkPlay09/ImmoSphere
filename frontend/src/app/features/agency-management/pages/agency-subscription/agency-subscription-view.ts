import { HttpErrorResponse } from '@angular/common/http';

import { pluralKey } from '../../../../shared/avis/utils/avis-format';
import { toLocale } from '../../../../shared/utils/format-rating';
import { apiErrorCode } from '../../forms/agency-api-errors';
import { AgencySubscription, AgencySubscriptionPlan } from '../../models/agency-subscription.model';

export const SUBSCRIPTION_KEYS = 'agencyManagement.subscription';

const PERCENT = 100;
const MONTHLY_DURATION_DAYS = 30;
/** Valeur de repli alignée sur `RegleAbonnementAgence.LimiteGratuiteParDefaut` si absente du payload. */
export const DEFAULT_FREE_LISTING_LIMIT = 2;
const ISO_DATE = /^(\d{4})-(\d{2})-(\d{2})$/;
const CANCEL_CONFLICT_CODES = new Set(['SUBSCRIPTION_ALREADY_CANCELLED', 'NO_ACTIVE_SUBSCRIPTION']);

/** Texte traduisible : clé et paramètres. */
export interface TranslatedText {
  key: string;
  params?: Record<string, string | number>;
}

/** Date ISO (« 2026-12-04 ») en toutes lettres selon la langue (« 4 décembre 2026 ») ; chaîne vide si invalide. */
export function formatPlanDate(isoDate: string, language: string | null | undefined): string {
  const match = ISO_DATE.exec(isoDate);
  if (!match) {
    return '';
  }
  // Date locale (et non UTC) : le jour affiché ne dépend pas du fuseau horaire.
  const date = new Date(Number(match[1]), Number(match[2]) - 1, Number(match[3]));
  return new Intl.DateTimeFormat(toLocale(language), {
    day: 'numeric',
    month: 'long',
    year: 'numeric',
  }).format(date);
}

/** Engagement : durée de la formule et date de début, si elles sont renseignées. */
export function commitmentText(
  plan: AgencySubscriptionPlan,
  language: string | null | undefined,
): TranslatedText {
  const since = plan.startDate ? formatPlanDate(plan.startDate, language) : '';
  if (plan.durationDays === null) {
    return since
      ? { key: `${SUBSCRIPTION_KEYS}.plan.since`, params: { date: since } }
      : { key: `${SUBSCRIPTION_KEYS}.plan.noDuration` };
  }
  if (plan.durationDays === MONTHLY_DURATION_DAYS) {
    return since
      ? { key: `${SUBSCRIPTION_KEYS}.plan.monthlySince`, params: { date: since } }
      : { key: `${SUBSCRIPTION_KEYS}.plan.monthly` };
  }
  const key = pluralKey(`${SUBSCRIPTION_KEYS}.plan.duration`, plan.durationDays);
  return since
    ? { key: `${key}Since`, params: { count: plan.durationDays, date: since } }
    : { key, params: { count: plan.durationDays } };
}

/** Durée d'une formule dans le catalogue des formules disponibles. */
export function planDurationText(durationDays: number | null): TranslatedText {
  if (durationDays === null) {
    return { key: `${SUBSCRIPTION_KEYS}.plan.noDuration` };
  }
  if (durationDays === MONTHLY_DURATION_DAYS) {
    return { key: `${SUBSCRIPTION_KEYS}.plan.monthly` };
  }
  return {
    key: pluralKey(`${SUBSCRIPTION_KEYS}.plan.duration`, durationDays),
    params: { count: durationDays },
  };
}

/** Limite d'annonces d'une formule dans le catalogue des formules disponibles (`null` = illimité). */
export function planLimitKey(listingLimit: number | null): string {
  if (listingLimit === null) {
    return `${SUBSCRIPTION_KEYS}.plansDialog.listingLimitUnlimited`;
  }
  return pluralKey(`${SUBSCRIPTION_KEYS}.plansDialog.listingLimit`, listingLimit);
}

/** Renouvellement / échéance selon l'état actif ou résilié de la formule. */
export function renewalText(
  plan: AgencySubscriptionPlan,
  language: string | null | undefined,
): TranslatedText {
  const end = plan.endDate ? formatPlanDate(plan.endDate, language) : '';
  if (plan.status === 'CANCELLED') {
    return end
      ? { key: `${SUBSCRIPTION_KEYS}.plan.cancelledEndsOn`, params: { date: end } }
      : { key: `${SUBSCRIPTION_KEYS}.plan.cancelledNoEnd` };
  }
  return end
    ? { key: `${SUBSCRIPTION_KEYS}.plan.endsOn`, params: { date: end } }
    : { key: `${SUBSCRIPTION_KEYS}.plan.noEnd` };
}

/** Clé de message d'erreur pour une demande de résiliation. */
export function cancelErrorKey(error: unknown): string {
  const code = apiErrorCode(error);
  if (code && CANCEL_CONFLICT_CODES.has(code)) {
    return `${SUBSCRIPTION_KEYS}.cancelDialog.errors.${code}`;
  }
  if (code?.startsWith('AGENCE_')) {
    return `agencyManagement.errors.${code}`;
  }
  const offline = error instanceof HttpErrorResponse && error.status === 0;
  return `${SUBSCRIPTION_KEYS}.cancelDialog.errors.${offline ? 'network' : 'failed'}`;
}

/** Indique qu'une erreur de résiliation provient d'un conflit d'état serveur (409). */
export function isCancelConflict(error: unknown): boolean {
  const code = apiErrorCode(error);
  return code !== null && CANCEL_CONFLICT_CODES.has(code);
}

/**
 * Position des annonces publiées par rapport à la limite : `full` quand plus aucune publication n'est permise,
 * `over` quand la limite est dépassée (retour en gratuit avec plus de 2 annonces déjà publiées).
 */
export type ListingQuotaState = 'ok' | 'full' | 'over';

export function listingQuotaState(
  publishedListingsCount: number,
  listingLimit: number | null,
): ListingQuotaState {
  if (listingLimit === null || listingLimit <= 0 || publishedListingsCount < listingLimit) {
    return 'ok';
  }
  return publishedListingsCount === listingLimit ? 'full' : 'over';
}

/** Part de la limite d'annonces utilisée, de 0 à 100 (barre de progression) ; 0 si illimité. */
export function usagePercent({ publishedListingsCount, listingLimit }: AgencySubscription): number {
  if (listingLimit === null || listingLimit <= 0) {
    return 0;
  }
  return Math.min(PERCENT, Math.round((publishedListingsCount / listingLimit) * PERCENT));
}

/** Limite gratuite réelle issue du backend (ou de la limite active si l'agence est déjà en gratuit). */
export function freeListingLimitOf(subscription: AgencySubscription): number {
  if (typeof subscription.freeListingLimit === 'number' && subscription.freeListingLimit > 0) {
    return subscription.freeListingLimit;
  }
  if (
    subscription.subscription?.status !== 'ACTIVE' &&
    subscription.listingLimit !== null &&
    subscription.listingLimit > 0
  ) {
    return subscription.listingLimit;
  }
  return DEFAULT_FREE_LISTING_LIMIT;
}

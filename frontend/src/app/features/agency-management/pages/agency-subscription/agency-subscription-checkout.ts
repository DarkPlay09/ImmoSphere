import { HttpErrorResponse } from '@angular/common/http';

import { toLocale } from '../../../../shared/utils/format-rating';
import { apiErrorCode } from '../../forms/agency-api-errors';
import {
  AgencyAvailablePlan,
  AgencySubscriptionPlan,
} from '../../models/agency-subscription.model';
import { SUBSCRIPTION_KEYS } from './agency-subscription-view';

/** Parcours payant ouvert par la page : souscrire une formule ou renouveler l'abonnement actif. */
export type CheckoutMode = 'subscribe' | 'renew';

/** Devise supposée des prix de la table `abonnement` (plateforme belge). */
export const PLAN_CURRENCY = 'EUR';

export const CHECKOUT_KEYS = `${SUBSCRIPTION_KEYS}.checkout`;

const MS_PER_DAY = 86_400_000;
const MONTHLY_DURATION_DAYS = 30;
const ISO_DATE_LENGTH = 10;
const PAYMENT_DECLINED = 'PAYMENT_DECLINED';
const CONFLICT_CODES = new Set([
  'PLAN_NOT_FOUND',
  'PLAN_NOT_SUBSCRIBABLE',
  'SUBSCRIPTION_ALREADY_ACTIVE',
  'SUBSCRIPTION_CHANGED',
  'NO_ACTIVE_SUBSCRIPTION',
  'CHECKOUT_PENDING',
]);

/** Période facturée : dates ISO de validité et, pour un renouvellement, l'échéance actuelle. */
export interface CheckoutPeriod {
  startDate: string;
  endDate: string;
  previousEndDate: string | null;
}

/** Issue d'un échec : paiement refusé (6a), conflit d'état serveur ou erreur technique (6b), avec sa clé. */
export interface CheckoutFailure {
  kind: 'declined' | 'conflict' | 'error';
  key: string;
}

/** Date du jour en UTC (« 2026-12-04 »), comme le serveur qui fixe la date de début. */
export function todayIso(now: Date = new Date()): string {
  return now.toISOString().slice(0, ISO_DATE_LENGTH);
}

/** Ajoute des jours à une date ISO, sans effet de fuseau horaire ni d'heure d'été. */
export function addDays(isoDate: string, days: number): string {
  const [year, month, day] = isoDate.split('-').map(Number);
  return new Date(Date.UTC(year, month - 1, day) + days * MS_PER_DAY)
    .toISOString()
    .slice(0, ISO_DATE_LENGTH);
}

/**
 * Ajoute une période à une date ISO : un mois calendaire pour la formule mensuelle (30 jours, comme `DateOnly.AddMonths(1)`),
 * sinon le nombre de jours configuré.
 */
export function addPlanPeriod(isoDate: string, durationDays: number): string {
  if (durationDays !== MONTHLY_DURATION_DAYS) {
    return addDays(isoDate, durationDays);
  }
  const [year, month, day] = isoDate.split('-').map(Number);
  const targetMonthIndex = month; // month est 1-based, donc index 0-based du mois suivant.
  const lastDayOfTargetMonth = new Date(Date.UTC(year, targetMonthIndex + 1, 0)).getUTCDate();
  const clampedDay = Math.min(day, lastDayOfTargetMonth);
  return new Date(Date.UTC(year, targetMonthIndex, clampedDay))
    .toISOString()
    .slice(0, ISO_DATE_LENGTH);
}

/** Offre présentée au récapitulatif : formule, durée et prix facturés, période de validité. */
export interface CheckoutOffer {
  planName: string;
  durationDays: number;
  price: number;
  period: CheckoutPeriod;
}

/** Prix strictement positif et durée d'une formule payante souscriptible en ligne ; `null` sinon. */
function billing(plan: AgencyAvailablePlan): { price: number; durationDays: number } | null {
  const { price, durationDays } = plan;
  return price !== null && price > 0 && durationDays !== null && durationDays > 0
    ? { price, durationDays }
    : null;
}

/** Une formule payante se souscrit en ligne si elle a un prix (> 0) et une durée. */
export function isPlanSubscribable(plan: AgencyAvailablePlan): boolean {
  return billing(plan) !== null;
}

/** Souscription : du jour à la fin de la période d'un mois ; `null` si la formule n'est pas souscriptible. */
export function subscribeOffer(plan: AgencyAvailablePlan, today: string): CheckoutOffer | null {
  const terms = billing(plan);
  if (!terms) {
    return null;
  }
  const period = {
    startDate: today,
    endDate: addPlanPeriod(today, terms.durationDays),
    previousEndDate: null,
  };
  return { planName: plan.name, ...terms, period };
}

/**
 * Renouvellement : la nouvelle période commence à l'échéance actuelle et dure un mois, sans
 * perdre les jours restants (comme le serveur) ; `null` si l'échéance ou la formule ne le permettent pas.
 */
export function renewOffer(
  current: AgencySubscriptionPlan,
  plan: AgencyAvailablePlan,
): CheckoutOffer | null {
  const terms = billing(plan);
  if (!terms || current.endDate === null) {
    return null;
  }
  const period = {
    startDate: current.endDate,
    endDate: addPlanPeriod(current.endDate, terms.durationDays),
    previousEndDate: current.endDate,
  };
  return { planName: plan.name, ...terms, period };
}

/** Prix en euros selon la langue (« 19,99 € »). */
export function formatPrice(price: number, language: string | null | undefined): string {
  return new Intl.NumberFormat(toLocale(language), {
    style: 'currency',
    currency: PLAN_CURRENCY,
  }).format(price);
}

/** Classe l'échec d'une souscription ou d'un renouvellement et choisit son message. */
export function checkoutFailure(error: unknown): CheckoutFailure {
  const code = apiErrorCode(error);
  if (code === 'CHECKOUT_UNAVAILABLE') {
    return { kind: 'error', key: `${CHECKOUT_KEYS}.errors.CHECKOUT_UNAVAILABLE` };
  }
  if (code === PAYMENT_DECLINED) {
    return { kind: 'declined', key: `${CHECKOUT_KEYS}.declined.description` };
  }
  if (code && CONFLICT_CODES.has(code)) {
    return { kind: 'conflict', key: `${CHECKOUT_KEYS}.errors.${code}` };
  }
  if (code?.startsWith('AGENCE_')) {
    return { kind: 'error', key: `agencyManagement.errors.${code}` };
  }
  const offline = error instanceof HttpErrorResponse && error.status === 0;
  return { kind: 'error', key: `${CHECKOUT_KEYS}.errors.${offline ? 'network' : 'failed'}` };
}

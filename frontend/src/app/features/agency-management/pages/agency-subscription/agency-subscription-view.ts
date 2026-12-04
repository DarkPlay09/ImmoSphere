import { pluralKey } from '../../../../shared/avis/utils/avis-format';
import { toLocale } from '../../../../shared/utils/format-rating';
import { AgencySubscription, AgencySubscriptionPlan } from '../../models/agency-subscription.model';

export const SUBSCRIPTION_KEYS = 'agencyManagement.subscription';

const PERCENT = 100;
const ISO_DATE = /^(\d{4})-(\d{2})-(\d{2})$/;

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
  return new Intl.DateTimeFormat(toLocale(language), { day: 'numeric', month: 'long', year: 'numeric' }).format(date);
}

/** Engagement : durée de la formule et date de début, si elles sont renseignées. */
export function commitmentText(plan: AgencySubscriptionPlan, language: string | null | undefined): TranslatedText {
  const since = plan.startDate ? formatPlanDate(plan.startDate, language) : '';
  if (plan.durationDays === null) {
    return since ? { key: `${SUBSCRIPTION_KEYS}.plan.since`, params: { date: since } } : { key: `${SUBSCRIPTION_KEYS}.plan.noDuration` };
  }
  const key = pluralKey(`${SUBSCRIPTION_KEYS}.plan.duration`, plan.durationDays);
  return since
    ? { key: `${key}Since`, params: { count: plan.durationDays, date: since } }
    : { key, params: { count: plan.durationDays } };
}

/** Renouvellement : date d'échéance de la période en cours, ou « Sans échéance ». */
export function renewalText(plan: AgencySubscriptionPlan, language: string | null | undefined): TranslatedText {
  const end = plan.endDate ? formatPlanDate(plan.endDate, language) : '';
  return end ? { key: `${SUBSCRIPTION_KEYS}.plan.endsOn`, params: { date: end } } : { key: `${SUBSCRIPTION_KEYS}.plan.noEnd` };
}

/** Part de la limite d'annonces utilisée, de 0 à 100 (barre de progression). */
export function usagePercent({ publishedListingsCount, listingLimit }: AgencySubscription): number {
  if (listingLimit <= 0) {
    return 0;
  }
  return Math.min(PERCENT, Math.round((publishedListingsCount / listingLimit) * PERCENT));
}

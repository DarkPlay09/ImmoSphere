import { HttpErrorResponse } from '@angular/common/http';

import type { LanguageCode } from '../../../core/i18n/language.model';
import type {
  AdminFaqPayload,
  AdminFaqQuestion,
  FaqTexts,
  ProRequestDecision,
  ProRequestSummary,
  TermsContents,
} from '../models/admin-content.model';
import { apiErrorCode } from './admin-administrators/admin-administrators-view';

/** Langues de saisie, le français (obligatoire, repli du site public) en premier. */
export const ADMIN_CONTENT_LANGUAGES: readonly LanguageCode[] = ['fr', 'nl', 'de', 'en'];

const REFERENCE_PREFIXES = { agence: 'AG', notaire: 'NO' } as const;
const AGENCY_REFERENCE_DIGITS = 4;
const NOTARY_REFERENCE_LENGTH = 8;
const BYTES_PER_KILOBYTE = 1024;

const ERROR_KEYS: Readonly<Record<string, string>> = {
  ADMIN_REQUIRED: 'admin.errors.forbidden',
  SEARCH_TOO_LONG: 'admin.errors.searchTooLong',
  PRO_REQUEST_NOT_FOUND: 'admin.proRequests.errors.notFound',
  PRO_REQUEST_ALREADY_PROCESSED: 'admin.proRequests.errors.alreadyProcessed',
  AGENCY_CREATION_CONFLICT: 'admin.proRequests.errors.agencyCreationConflict',
  REJECTION_REASON_REQUIRED: 'admin.proRequests.errors.reasonRequired',
  SUPPORTING_DOCUMENT_NOT_FOUND: 'admin.proRequests.errors.documentNotFound',
  ADMIN_TEXT_TOO_LONG: 'admin.content.errors.textTooLong',
  FAQ_NOT_FOUND: 'admin.faq.errors.notFound',
  FAQ_QUESTION_REQUIRED: 'admin.faq.errors.frenchRequired',
  FAQ_ANSWER_REQUIRED: 'admin.faq.errors.frenchRequired',
  FAQ_TRANSLATION_INCOMPLETE: 'admin.faq.errors.translationIncomplete',
  FAQ_CATEGORY_UNKNOWN: 'admin.faq.errors.categoryUnknown',
  TERMS_TEXT_REQUIRED: 'admin.terms.errors.frenchRequired',
  TERMS_NO_DRAFT: 'admin.terms.errors.noDraft',
};

/** Clé de traduction du message d'erreur d'une action sur les demandes, la FAQ ou les conditions. */
export function adminContentErrorKey(error: unknown): string {
  const code = apiErrorCode(error);
  if (code && ERROR_KEYS[code]) {
    return ERROR_KEYS[code];
  }
  if (error instanceof HttpErrorResponse && error.status === 403) {
    return 'admin.errors.forbidden';
  }
  return 'admin.errors.actionFailed';
}

/** Décision enregistrée renvoyée avec un 409 PRO_REQUEST_ALREADY_PROCESSED. */
export function extractProRequestDecision(error: unknown): ProRequestDecision | null {
  if (!(error instanceof HttpErrorResponse) || !error.error || typeof error.error !== 'object') {
    return null;
  }
  const decision = (error.error as { decision?: Partial<ProRequestDecision> }).decision;
  return decision && typeof decision.statut === 'string' && typeof decision.dateDecisionUtc === 'string'
    ? (decision as ProRequestDecision)
    : null;
}

/** Référence lisible : AG-0012 pour une création d'agence, NO-1A2B3C4D pour une vérification notaire. */
export function proRequestDisplayReference(request: Pick<ProRequestSummary, 'type' | 'reference'>): string {
  const prefix = REFERENCE_PREFIXES[request.type];
  const body =
    request.type === 'agence'
      ? request.reference.padStart(AGENCY_REFERENCE_DIGITS, '0')
      : request.reference.replaceAll('-', '').slice(0, NOTARY_REFERENCE_LENGTH).toUpperCase();
  return `${prefix}-${body}`;
}

export function requesterFullName(request: Pick<ProRequestSummary, 'demandeurPrenom' | 'demandeurNom'>): string {
  return `${request.demandeurPrenom} ${request.demandeurNom}`.trim();
}

/** Taille arrondie au kilo-octet supérieur (au moins 1), l'unité est traduite dans le template. */
export function fileSizeInKilobytes(bytes: number): number {
  return Math.max(1, Math.ceil(bytes / BYTES_PER_KILOBYTE));
}

// ==========================================
// FAQ
// ==========================================

export type FaqFormTexts = Record<LanguageCode, { question: string; reponse: string }>;

export interface FaqFormValue {
  readonly categorie: string;
  readonly textes: FaqFormTexts;
}

export function emptyFaqForm(): FaqFormValue {
  return { categorie: '', textes: toFormTexts({}) };
}

export function faqFormFromQuestion(question: AdminFaqQuestion): FaqFormValue {
  return { categorie: question.categorie ?? '', textes: toFormTexts(question.textes) };
}

/**
 * Clé d'erreur de saisie, ou null si le formulaire est valide :
 * le français est complet, chaque autre langue est complète ou vide (mêmes règles que l'API).
 */
export function faqFormErrorKey(form: FaqFormValue): string | null {
  for (const language of ADMIN_CONTENT_LANGUAGES) {
    const question = form.textes[language].question.trim();
    const reponse = form.textes[language].reponse.trim();
    if (language === 'fr' && (!question || !reponse)) {
      return 'admin.faq.errors.frenchRequired';
    }
    if (Boolean(question) !== Boolean(reponse)) {
      return 'admin.faq.errors.translationIncomplete';
    }
  }
  return null;
}

/** Les langues laissées vides ne sont pas envoyées. */
export function faqPayloadFromForm(form: FaqFormValue): AdminFaqPayload {
  const textes: FaqTexts = {};
  for (const language of ADMIN_CONTENT_LANGUAGES) {
    const question = form.textes[language].question.trim();
    const reponse = form.textes[language].reponse.trim();
    if (question && reponse) {
      textes[language] = { question, reponse };
    }
  }
  return { categorie: form.categorie || null, textes };
}

/** Langues renseignées d'une question, pour les pastilles de la liste. */
export function filledLanguages(textes: FaqTexts): readonly LanguageCode[] {
  return ADMIN_CONTENT_LANGUAGES.filter((language) => Boolean(textes[language]?.question));
}

// ==========================================
// CONDITIONS D'UTILISATION
// ==========================================

export type TermsFormValue = Record<LanguageCode, string>;

export function termsFormFrom(contents: TermsContents | null | undefined): TermsFormValue {
  return {
    fr: contents?.fr ?? '',
    nl: contents?.nl ?? '',
    de: contents?.de ?? '',
    en: contents?.en ?? '',
  };
}

export function isTermsFormPublishable(form: TermsFormValue): boolean {
  return form.fr.trim().length > 0;
}

function toFormTexts(textes: FaqTexts): FaqFormTexts {
  const result = {} as FaqFormTexts;
  for (const language of ADMIN_CONTENT_LANGUAGES) {
    result[language] = {
      question: textes[language]?.question ?? '',
      reponse: textes[language]?.reponse ?? '',
    };
  }
  return result;
}

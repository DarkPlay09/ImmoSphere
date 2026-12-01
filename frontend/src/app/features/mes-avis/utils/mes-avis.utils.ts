import { HttpErrorResponse } from '@angular/common/http';
import { AbstractControl, ValidationErrors } from '@angular/forms';

import { MAX_RATING } from '../../../shared/avis/utils/avis-rating';
import { toLocale } from '../../../shared/utils/format-rating';
import { AchatAvecAvis, AchatAvis } from '../models/achat-avis.model';

/** Longueur maximale d'un message, identique à la limite du back (`AvisVente.CommentaireLongueurMax`). */
export const COMMENT_MAX_LENGTH = 1000;

/** Notes proposées dans la liste déroulante, de 1 à 5. */
export const RATING_OPTIONS: readonly number[] = Array.from({ length: MAX_RATING }, (_, index) => index + 1);

/** Image affichée quand le bien n'a pas de photo, comme les vignettes de la recherche. */
export const PROPERTY_IMAGE_FALLBACK = '/logo/logo-immosphere.png';

/** Codes d'erreur du back traduits sous `mesAvis.errors`. */
const KNOWN_ERROR_CODES: readonly string[] = [
  'AVIS_COMMENT_REQUIRED',
  'AVIS_COMMENT_TOO_LONG',
  'AVIS_RATING_INVALID',
  'VENTE_NOT_FOUND',
  'AVIS_ALREADY_EXISTS',
  'AVIS_NOT_FOUND',
  'AUTHENTICATION_REQUIRED',
];
const HTTP_UNAUTHORIZED = 401;
const HTTP_NETWORK_ERROR = 0;

export interface AchatsGroupes {
  /** Achats sans avis : le formulaire de publication est proposé. */
  aEvaluer: AchatAvis[];
  /** Achats dont l'avis est publié : il est affiché avec la poubelle. */
  publies: AchatAvecAvis[];
}

/** Sépare les achats à évaluer de ceux qui ont déjà leur avis, en gardant l'ordre reçu. */
export function groupAchats(achats: readonly AchatAvis[]): AchatsGroupes {
  return {
    aEvaluer: achats.filter((achat) => achat.review === null),
    publies: achats.filter((achat): achat is AchatAvecAvis => achat.review !== null),
  };
}

/** Clé de traduction d'une erreur de l'API : son code stable s'il est connu, sinon réseau ou erreur inattendue. */
export function errorKey(error: unknown): string {
  const code = error instanceof HttpErrorResponse ? (error.error as { code?: unknown } | null)?.code : undefined;
  if (typeof code === 'string' && KNOWN_ERROR_CODES.includes(code)) {
    return `mesAvis.errors.${code}`;
  }

  const isNetworkError = error instanceof HttpErrorResponse && error.status === HTTP_NETWORK_ERROR;
  return isNetworkError ? 'mesAvis.errors.network' : 'mesAvis.errors.unexpected';
}

export function isUnauthorized(error: unknown): boolean {
  return error instanceof HttpErrorResponse && error.status === HTTP_UNAUTHORIZED;
}

/** Date complète selon la langue du site (« 15 juin 2026 »). Date invalide : chaîne vide. */
export function formatLongDate(isoDate: string, language: string | null | undefined): string {
  const date = new Date(isoDate);
  if (Number.isNaN(date.getTime())) {
    return '';
  }

  return new Intl.DateTimeFormat(toLocale(language), { day: 'numeric', month: 'long', year: 'numeric' }).format(date);
}

export function propertyImage(imageUrl: string | null): string {
  return imageUrl?.trim() || PROPERTY_IMAGE_FALLBACK;
}

/** Validateur : refuse un message vide ou fait uniquement d'espaces (le back applique la même règle). */
export function notBlank(control: AbstractControl<string | null>): ValidationErrors | null {
  return (control.value ?? '').trim().length === 0 ? { required: true } : null;
}

/** Validateur : longueur maximale mesurée après suppression des espaces de début et de fin, comme le back. */
export function trimmedMaxLength(control: AbstractControl<string | null>): ValidationErrors | null {
  const length = (control.value ?? '').trim().length;
  return length > COMMENT_MAX_LENGTH ? { maxlength: { requiredLength: COMMENT_MAX_LENGTH, actualLength: length } } : null;
}

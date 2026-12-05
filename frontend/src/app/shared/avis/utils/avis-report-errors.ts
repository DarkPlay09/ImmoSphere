import { HttpErrorResponse } from '@angular/common/http';

const REPORT_ERROR_PREFIX = 'reviewReport.errors';

const KNOWN_REPORT_CODES = new Set([
  'AVIS_NOT_FOUND',
  'AVIS_ALREADY_REPORTED',
  'CANNOT_REPORT_OWN_REVIEW',
  'REPORT_REASON_REQUIRED',
  'REPORT_REASON_INVALID',
  'REPORT_COMMENT_TOO_LONG',
]);

/** Extrait le code d'erreur stable renvoyé par l'API (`{ code, message }`). */
export function reportApiErrorCode(error: unknown): string | null {
  if (!(error instanceof HttpErrorResponse) || typeof error.error !== 'object' || error.error === null) {
    return null;
  }

  const code = (error.error as { code?: unknown }).code;
  return typeof code === 'string' ? code : null;
}

/** Clé de traduction correspondant à une erreur de signalement d'avis. */
export function reportErrorKey(error: unknown): string {
  const code = reportApiErrorCode(error);
  if (code && KNOWN_REPORT_CODES.has(code)) {
    return `${REPORT_ERROR_PREFIX}.${code}`;
  }

  const offline = error instanceof HttpErrorResponse && error.status === 0;
  return `${REPORT_ERROR_PREFIX}.${offline ? 'network' : 'save'}`;
}

/** Indique que l'avis a déjà été signalé par l'utilisateur connecté (409 `AVIS_ALREADY_REPORTED`). */
export function isReportAlreadyReportedError(error: unknown): boolean {
  return reportApiErrorCode(error) === 'AVIS_ALREADY_REPORTED';
}

/** Indique que l'avis n'est plus disponible ou n'appartient pas à l'agence (404 `AVIS_NOT_FOUND`). */
export function isReportUnavailableError(error: unknown): boolean {
  return reportApiErrorCode(error) === 'AVIS_NOT_FOUND';
}

/** Indique que l'utilisateur tente de signaler son propre avis (409 `CANNOT_REPORT_OWN_REVIEW`). */
export function isReportOwnReviewError(error: unknown): boolean {
  return reportApiErrorCode(error) === 'CANNOT_REPORT_OWN_REVIEW';
}

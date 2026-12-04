import { HttpErrorResponse } from '@angular/common/http';

const PAYLOAD_TOO_LARGE = 413;

/** Code d'erreur stable renvoyé par l'API (`{ code, message }`), s'il existe. */
export function apiErrorCode(error: unknown): string | null {
  if (!(error instanceof HttpErrorResponse)) {
    return null;
  }
  if (error.status === PAYLOAD_TOO_LARGE) {
    return 'AGENCE_LOGO_TOO_LARGE';
  }
  const code = (error.error as { code?: unknown } | null)?.code;
  return typeof code === 'string' ? code : null;
}

/** Message général (hors champ) d'un échec d'enregistrement : la saisie est toujours conservée. */
export function globalErrorKey(error: unknown): string {
  const status = error instanceof HttpErrorResponse ? error.status : -1;
  const code = apiErrorCode(error);
  if (status === 0) {
    return 'agencyManagement.errors.network';
  }
  // Seuls les codes de cet espace ont une traduction (les autres, comme une session expirée, restent génériques).
  if (code?.startsWith('AGENCE_')) {
    return `agencyManagement.errors.${code}`;
  }
  return 'agencyManagement.errors.server';
}

/**
 * Message d'un échec de chargement d'une page de l'espace : code de l'espace traduit,
 * sinon `<prefixe>.errors.network` (serveur injoignable) ou `<prefixe>.errors.load`.
 */
export function loadErrorKey(error: unknown, keysPrefix: string): string {
  const code = apiErrorCode(error);
  if (code?.startsWith('AGENCE_')) {
    return `agencyManagement.errors.${code}`;
  }
  const offline = error instanceof HttpErrorResponse && error.status === 0;
  return `${keysPrefix}.errors.${offline ? 'network' : 'load'}`;
}

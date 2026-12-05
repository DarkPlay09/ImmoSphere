import { HttpErrorResponse } from '@angular/common/http';

import { apiErrorCode } from '../../forms/agency-api-errors';

const KEYS = 'agencyManagement.promoteManager';

/** Codes de l'API après lesquels l'équipe a changé : la promotion ne peut plus être tentée. */
const OUTDATED_CODES = ['AGENT_NOT_FOUND', 'AGENT_ALREADY_MANAGER'];

/** Échec de la promotion : message à afficher, et vrai si un nouvel essai a du sens (réseau, serveur). */
export interface PromoteFailure {
  messageKey: string;
  retryable: boolean;
}

/**
 * Traduit l'échec de la promotion : agent parti (404) ou déjà gestionnaire (409, y compris par une course),
 * erreur d'accès de l'espace, coupure réseau ou erreur du serveur.
 */
export function promoteFailure(error: unknown): PromoteFailure {
  const code = apiErrorCode(error);
  if (code !== null && OUTDATED_CODES.includes(code)) {
    return { messageKey: `${KEYS}.errors.${code}`, retryable: false };
  }
  if (code?.startsWith('AGENCE_')) {
    return { messageKey: `agencyManagement.errors.${code}`, retryable: false };
  }
  const offline = error instanceof HttpErrorResponse && error.status === 0;
  return { messageKey: `${KEYS}.errors.${offline ? 'network' : 'server'}`, retryable: true };
}

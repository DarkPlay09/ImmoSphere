import { HttpErrorResponse } from '@angular/common/http';
import { Router, UrlTree } from '@angular/router';

import { loginRedirect } from '../../auth/guards/authenticated.guard';

export const AGENCY_ACCESS_DENIED_ROUTE = '/agency-access-denied';

/** Raison du refus affichée par la page d'accès refusé. */
export type AgencyAccessDeniedReason = 'forbidden' | 'no-agency' | 'error';

/**
 * Redirection commune aux gardes de l'espace agence, d'après la réponse de l'API : non connecté (401) →
 * connexion avec retour sur la page demandée ; sinon → page de refus explicite (403, 404, autre).
 */
export function agencyAccessRefusal(router: Router, error: unknown, requestedUrl: string): UrlTree {
  const status = error instanceof HttpErrorResponse ? error.status : 0;
  if (status === 401) {
    return loginRedirect(router, requestedUrl);
  }

  const reason: AgencyAccessDeniedReason =
    status === 403 ? 'forbidden' : status === 404 ? 'no-agency' : 'error';
  return router.createUrlTree([AGENCY_ACCESS_DENIED_ROUTE], { queryParams: { reason } });
}

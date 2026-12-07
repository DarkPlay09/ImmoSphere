import { HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { CanActivateFn, Router, UrlTree } from '@angular/router';
import { catchError, map, of } from 'rxjs';

import { loginRedirect } from '../../auth/guards/authenticated.guard';
import { AgencyProfileStore } from '../data-access/agency-profile.store';

export const AGENCY_ACCESS_DENIED_ROUTE = '/agency-access-denied';

/** Raison du refus affichée par la page d'accès refusé. */
export type AgencyAccessDeniedReason = 'forbidden' | 'no-agency' | 'error';

/**
 * Espace de gestion réservé à l'agent gestionnaire de son agence (UC26).
 * L'API décide (401, 403, 404) : non connecté → connexion avec retour sur la page demandée, sinon → page de
 * refus explicite.
 */
export const agencyManagerGuard: CanActivateFn = (_route, state) => {
  const router = inject(Router);

  return inject(AgencyProfileStore)
    .load()
    .pipe(
      map(() => true),
      catchError((error: unknown) => of(refusal(router, error, state.url))),
    );
};

function refusal(router: Router, error: unknown, requestedUrl: string): UrlTree {
  const status = error instanceof HttpErrorResponse ? error.status : 0;
  if (status === 401) {
    return loginRedirect(router, requestedUrl);
  }

  const reason: AgencyAccessDeniedReason = status === 403 ? 'forbidden' : status === 404 ? 'no-agency' : 'error';
  return router.createUrlTree([AGENCY_ACCESS_DENIED_ROUTE], { queryParams: { reason } });
}

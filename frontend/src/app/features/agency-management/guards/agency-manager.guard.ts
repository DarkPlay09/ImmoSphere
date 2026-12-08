import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { catchError, map, of } from 'rxjs';

import { AgencyProfileStore } from '../data-access/agency-profile.store';
import { agencyAccessRefusal } from './agency-access-refusal';

/**
 * Pages réservées à l'agent gestionnaire de son agence (UC26). L'API décide (401, 403, 404) : non connecté →
 * connexion avec retour sur la page demandée, sinon → page de refus explicite.
 */
export const agencyManagerGuard: CanActivateFn = (_route, state) => {
  const router = inject(Router);
  return inject(AgencyProfileStore)
    .load()
    .pipe(
      map(() => true),
      catchError((error: unknown) => of(agencyAccessRefusal(router, error, state.url))),
    );
};

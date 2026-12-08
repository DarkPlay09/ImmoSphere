import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { catchError, map, of } from 'rxjs';

import { AgencyMemberStore } from '../data-access/agency-member.store';
import { agencyAccessRefusal } from './agency-access-refusal';

/**
 * Entrée dans l'espace agence (UC26) : tout agent rattaché à une agence, gestionnaire ou non.
 * Les pages réservées au gestionnaire ajoutent `agencyManagerGuard`.
 */
export const agencyMemberGuard: CanActivateFn = (_route, state) => {
  const router = inject(Router);
  return inject(AgencyMemberStore)
    .load()
    .pipe(
      map(() => true),
      catchError((error: unknown) => of(agencyAccessRefusal(router, error, state.url))),
    );
};


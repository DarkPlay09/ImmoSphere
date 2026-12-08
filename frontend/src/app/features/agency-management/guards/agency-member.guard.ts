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

/** Page « Mon profil » de l'espace, seule page ouverte à l'agent simple. */
export const AGENCY_MY_PROFILE_ROUTE = '/agency/profile';

/**
 * Accueil de l'espace (`/agency`) : l'agent simple, qui n'a pas accès au tableau de bord, est envoyé sur
 * « Mon profil » au lieu de la page de refus. À placer avant `agencyManagerGuard`.
 */
export const agencyHomeGuard: CanActivateFn = () =>
  inject(AgencyMemberStore).isManager() || inject(Router).parseUrl(AGENCY_MY_PROFILE_ROUTE);

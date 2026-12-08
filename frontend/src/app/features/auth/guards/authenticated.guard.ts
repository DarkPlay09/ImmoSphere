import { inject } from '@angular/core';
import { toObservable } from '@angular/core/rxjs-interop';
import { CanActivateFn, Router, UrlTree } from '@angular/router';
import { filter, map, take } from 'rxjs';

import { AuthSessionService, AuthSessionStatus } from '../data-access/auth-session.service';
import { RETURN_URL_QUERY_PARAM } from '../data-access/post-login-redirect.service';

/** États où la session n'est pas encore connue : la garde attend la réponse de l'API. */
const PENDING_STATUSES: ReadonlySet<AuthSessionStatus> = new Set(['idle', 'loading']);

/** Page de connexion qui ramène ensuite à l'adresse demandée (`/login?returnUrl=…`). */
export function loginRedirect(router: Router, returnUrl: string): UrlTree {
  return router.createUrlTree(['/login'], { queryParams: { [RETURN_URL_QUERY_PARAM]: returnUrl } });
}

/**
 * Page réservée à un utilisateur connecté (I8) : un visiteur anonyme est envoyé à la connexion dès l'entrée,
 * avec retour sur la page ensuite, plutôt que d'échouer à l'enregistrement. Si la session ne peut pas être
 * vérifiée (API injoignable), la page s'ouvre et affiche ses propres erreurs.
 */
export const authenticatedGuard: CanActivateFn = (_route, state) => {
  const router = inject(Router);

  return toObservable(inject(AuthSessionService).status).pipe(
    filter((status) => !PENDING_STATUSES.has(status)),
    take(1),
    map((status) => (status === 'anonymous' ? loginRedirect(router, state.url) : true)),
  );
};

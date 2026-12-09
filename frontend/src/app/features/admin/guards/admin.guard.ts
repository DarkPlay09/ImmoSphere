import { HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { CanActivateFn, Router, UrlTree } from '@angular/router';
import { catchError, map, of } from 'rxjs';

import { loginRedirect } from '../../auth/guards/authenticated.guard';
import { AdminAccessStore } from '../data-access/admin-access.store';

export const ADMIN_ACCESS_DENIED_ROUTE = '/admin-access-denied';

export type AdminAccessDeniedReason = 'forbidden' | 'error';

/**
 * Protection de l'espace administrateur : vérifie le rôle auprès de `/api/admin/acces`.
 * 401 -> redirection vers `/login?returnUrl=...` ; 403 ou erreur -> page d'accès refusé.
 */
export const adminGuard: CanActivateFn = (_route, state) => {
  const router = inject(Router);
  const store = inject(AdminAccessStore);

  return store.load().pipe(
    map((): true => true),
    catchError((error: unknown) => of(adminAccessRefusal(router, error, state.url))),
  );
};

export function adminAccessRefusal(
  router: Router,
  error: unknown,
  requestedUrl: string,
): UrlTree {
  const status = error instanceof HttpErrorResponse ? error.status : 0;
  if (status === 401) {
    return loginRedirect(router, requestedUrl);
  }

  const reason: AdminAccessDeniedReason = status === 403 ? 'forbidden' : 'error';
  return router.createUrlTree([ADMIN_ACCESS_DENIED_ROUTE], { queryParams: { reason } });
}

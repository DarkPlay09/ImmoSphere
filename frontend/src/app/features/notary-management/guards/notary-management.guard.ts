import { HttpErrorResponse } from '@angular/common/http';

import { inject } from '@angular/core';

import { CanActivateChildFn, Router, UrlTree } from '@angular/router';

import { catchError, map, of } from 'rxjs';

import { AuthApiService } from '../../auth/data-access/auth-api.service';

export const NOTARY_ACCESS_DENIED_ROUTE = '/notary-access-denied';

export type NotaryAccessDeniedReason = 'forbidden' | 'unavailable' | 'error';

// ==========================================
// PROTECTION DE L'ESPACE NOTAIRE
// ==========================================

export const notaryManagementGuard: CanActivateChildFn = (_route, state) => {
  const router = inject(Router);

  const authApi = inject(AuthApiService);

  return authApi.getCurrentUser().pipe(
    map((user): true | UrlTree => {
      if (user.role === 'Notaire' && user.isVerified === true) {
        return true;
      }

      if (!user.role || (user.role === 'Notaire' && user.isVerified == null)) {
        return accessDenied(router, 'unavailable');
      }

      return accessDenied(router, 'forbidden');
    }),

    catchError((error: unknown) => {
      const status = error instanceof HttpErrorResponse ? error.status : 0;

      if (status === 401) {
        return of(
          router.createUrlTree(['/login'], {
            queryParams: {
              returnUrl: state.url,
            },
          }),
        );
      }

      return of(accessDenied(router, status === 403 ? 'forbidden' : 'error'));
    }),
  );
};

// ==========================================
// REDIRECTION EN CAS DE REFUS
// ==========================================

function accessDenied(router: Router, reason: NotaryAccessDeniedReason): UrlTree {
  return router.createUrlTree([NOTARY_ACCESS_DENIED_ROUTE], {
    queryParams: { reason },
  });
}

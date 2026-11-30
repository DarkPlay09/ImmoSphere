import { inject } from '@angular/core';
import { HttpInterceptorFn } from '@angular/common/http';

import { environment } from '../../../../../environments/environments';
import { AuthTokenService } from './auth-token.service';

export const authTokenInterceptor: HttpInterceptorFn = (request, next) => {
  // En développement, les cookies gèrent déjà l'authentification.
  if (environment.authSessionCookiesEnabled) {
    return next(request);
  }

  const tokenService = inject(AuthTokenService);
  const token = tokenService.getToken();

  // N'envoyer le JWT qu'aux endpoints de notre propre API.
  const apiPrefix = `${environment.apiUrl}/api/`;

  if (!token || !request.url.startsWith(apiPrefix)) {
    return next(request);
  }

  const authenticatedRequest = request.clone({
    setHeaders: {
      Authorization: `Bearer ${token}`,
    },
  });

  return next(authenticatedRequest);
};

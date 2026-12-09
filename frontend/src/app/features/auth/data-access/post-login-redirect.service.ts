import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, of } from 'rxjs';

import { AdminApiService } from '../../admin/data-access/admin-api.service';
import { AgencyMemberService } from '../../agency-management/data-access/agency-member.service';
import { ADMIN_ROOT } from '../../../layout/admin-layout/admin-navigation';
import { AGENCY_MANAGEMENT_ROOT } from '../../../layout/agency-management-layout/agency-management-navigation';

/** Page ouverte après la connexion quand aucune autre règle ne s'applique (comportement d'origine). */
export const DEFAULT_POST_LOGIN_URL = '/';

/** Paramètre d'URL d'une page demandée avant la connexion (`/login?returnUrl=/account/profile`). */
export const RETURN_URL_QUERY_PARAM = 'returnUrl';

/**
 * Adresse de retour acceptée seulement si elle reste sur le site (`/…`) :
 * `//autre-site` ou `/\autre-site` ouvriraient un autre domaine.
 */
export function safeReturnUrl(value: string | null): string | null {
  if (!value?.startsWith('/') || value.startsWith('//') || value.startsWith('/\\')) {
    return null;
  }
  return value;
}

/**
 * Destination après une connexion réussie :
 * 1) l'adresse de retour explicite,
 * 2) le tableau de bord administrateur pour un administrateur (Lot C),
 * 3) le tableau de bord agence pour un agent rattaché à une agence (US 26.9 et 26.11),
 * 4) sinon l'accueil.
 */
@Injectable({ providedIn: 'root' })
export class PostLoginRedirectService {
  private readonly adminApi = inject(AdminApiService);
  private readonly agencyMemberApi = inject(AgencyMemberService);

  resolve(returnUrl: string | null): Observable<string> {
    const explicitUrl = safeReturnUrl(returnUrl);
    if (explicitUrl) {
      return of(explicitUrl);
    }

    return this.adminApi.getAccess().pipe(
      map(() => ADMIN_ROOT),
      catchError(() =>
        this.agencyMemberApi.getProfile().pipe(
          map(() => AGENCY_MANAGEMENT_ROOT),
          catchError(() => of(DEFAULT_POST_LOGIN_URL)),
        ),
      ),
    );
  }
}

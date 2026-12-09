import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, of } from 'rxjs';

import { AgencyMemberService } from '../../agency-management/data-access/agency-member.service';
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
 * Destination après une connexion réussie (US 26.9 et 26.11) : l'adresse de retour explicite d'abord,
 * sinon le tableau de bord de l'espace agence pour tout agent rattaché à une agence (gestionnaire ou simple),
 * sinon l'accueil comme avant.
 */
@Injectable({ providedIn: 'root' })
export class PostLoginRedirectService {
  private readonly agencyMemberApi = inject(AgencyMemberService);

  resolve(returnUrl: string | null): Observable<string> {
    const explicitUrl = safeReturnUrl(returnUrl);
    if (explicitUrl) {
      return of(explicitUrl);
    }

    return this.agencyMemberApi.getProfile().pipe(
      map(() => AGENCY_MANAGEMENT_ROOT),
      catchError(() => of(DEFAULT_POST_LOGIN_URL)),
    );
  }
}

import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, of } from 'rxjs';

import { AgencyManagementService } from '../../agency-management/data-access/agency-management.service';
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
 * Destination après une connexion réussie (US 26.9) : l'adresse de retour explicite d'abord,
 * sinon le tableau de bord pour un agent gestionnaire, sinon l'accueil comme avant.
 * Le rôle de gestionnaire n'est pas dans la session : l'API du profil de l'agence le décide
 * (200 pour le gestionnaire, 403 ou 404 pour les autres), comme la garde de l'espace de gestion.
 */
@Injectable({ providedIn: 'root' })
export class PostLoginRedirectService {
  private readonly agencyApi = inject(AgencyManagementService);

  resolve(returnUrl: string | null): Observable<string> {
    const explicitUrl = safeReturnUrl(returnUrl);
    if (explicitUrl) {
      return of(explicitUrl);
    }

    return this.agencyApi.getProfile().pipe(
      map(() => AGENCY_MANAGEMENT_ROOT),
      catchError(() => of(DEFAULT_POST_LOGIN_URL)),
    );
  }
}

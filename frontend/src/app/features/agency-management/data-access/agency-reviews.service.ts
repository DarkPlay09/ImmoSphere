import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../../environments/environments';
import { AgencyReviewsPage } from '../models/agency-reviews.model';

/** Nombre d'avis par page, comme sur la page publique des avis. */
export const AGENCY_REVIEWS_PAGE_SIZE = 10;

/**
 * Avis clients de l'agence du gestionnaire connecté (UC26, US 26.6). Aucun identifiant d'agence n'est envoyé :
 * l'API la déduit de la session. Les erreurs HTTP sont propagées.
 */
@Injectable({ providedIn: 'root' })
export class AgencyReviewsService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/api/gestion/agence/avis`;

  getReviews(query: string, page: number): Observable<AgencyReviewsPage> {
    let params = new HttpParams().set('page', page).set('pageSize', AGENCY_REVIEWS_PAGE_SIZE);
    const search = query.trim();
    if (search) {
      params = params.set('q', search);
    }

    return this.http.get<AgencyReviewsPage>(this.apiUrl, {
      params,
      withCredentials: environment.authSessionCookiesEnabled,
    });
  }
}

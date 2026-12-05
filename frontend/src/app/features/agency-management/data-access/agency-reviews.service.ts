import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../../environments/environments';
import { AvisReportRequest, AvisReportResponse } from '../../../shared/avis/models/avis-report.model';
import { AgencyReviewReply, AgencyReviewStatusFilter, AgencyReviewsPage } from '../models/agency-reviews.model';

/** Nombre d'avis par page, comme sur la page publique des avis. */
export const AGENCY_REVIEWS_PAGE_SIZE = 10;

/**
 * Avis clients et réponses officielles de l'agence du gestionnaire connecté (UC26, US 26.6 + UC23).
 * Aucun identifiant d'agence n'est envoyé : l'API la déduit de la session. Les erreurs HTTP sont propagées.
 */
@Injectable({ providedIn: 'root' })
export class AgencyReviewsService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/api/gestion/agence/avis`;

  getReviews(
    query: string,
    page: number,
    status: AgencyReviewStatusFilter = 'tous',
  ): Observable<AgencyReviewsPage> {
    let params = new HttpParams().set('page', page).set('pageSize', AGENCY_REVIEWS_PAGE_SIZE);
    const search = query.trim();
    if (search) {
      params = params.set('q', search);
    }
    if (status !== 'tous') {
      params = params.set('statut', status);
    }

    return this.http.get<AgencyReviewsPage>(this.apiUrl, {
      params,
      withCredentials: environment.authSessionCookiesEnabled,
    });
  }

  publishReply(reviewId: number, text: string): Observable<AgencyReviewReply> {
    return this.http.post<AgencyReviewReply>(
      `${this.apiUrl}/${reviewId}/reponse`,
      { texte: text },
      { withCredentials: environment.authSessionCookiesEnabled },
    );
  }

  updateReply(reviewId: number, text: string): Observable<AgencyReviewReply> {
    return this.http.put<AgencyReviewReply>(
      `${this.apiUrl}/${reviewId}/reponse`,
      { texte: text },
      { withCredentials: environment.authSessionCookiesEnabled },
    );
  }

  /** Signale un avis client de l'agence pour modération (US 23.2). */
  reportReview(reviewId: number, request: AvisReportRequest): Observable<AvisReportResponse> {
    return this.http.post<AvisReportResponse>(
      `${this.apiUrl}/${reviewId}/signalement`,
      request,
      { withCredentials: environment.authSessionCookiesEnabled },
    );
  }
}

import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../../environments/environments';
import type {
  AdminUserDetail,
  AdminUsersFilters,
  AdminUsersPage,
  DeleteReviewResult,
  ModerationDecision,
  ReportedListingDetail,
  ReportedListingsFilters,
  ReportedListingsPage,
  ReportedReviewDetail,
  ReportedReviewsFilters,
  ReportedReviewsPage,
  SuspendUserPayload,
  UserSuspensionActive,
  UserWarningItem,
} from '../models/admin-moderation.model';

/**
 * Appels HTTP de la modération administrateur (UC 32, 33, 34).
 * Toutes les requêtes envoient le cookie de session (`withCredentials: true`).
 */
@Injectable({ providedIn: 'root' })
export class AdminModerationApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/api/admin`;

  // ==========================================
  // UTILISATEURS (UC 32)
  // ==========================================

  getUsers(filters: AdminUsersFilters): Observable<AdminUsersPage> {
    let params = new HttpParams()
      .set('statut', filters.statut)
      .set('signalements', filters.signalements)
      .set('typeCompte', filters.typeCompte)
      .set('tri', filters.tri)
      .set('page', String(filters.page))
      .set('taillePage', String(filters.pageSize));

    const query = filters.query.trim();
    if (query) {
      params = params.set('recherche', query);
    }

    return this.http.get<AdminUsersPage>(`${this.baseUrl}/utilisateurs`, {
      params,
      withCredentials: true,
    });
  }

  getUserDetail(userId: number): Observable<AdminUserDetail> {
    return this.http.get<AdminUserDetail>(`${this.baseUrl}/utilisateurs/${userId}`, {
      withCredentials: true,
    });
  }

  warnUser(userId: number, message: string): Observable<UserWarningItem> {
    return this.http.post<UserWarningItem>(
      `${this.baseUrl}/utilisateurs/${userId}/avertissements`,
      { message },
      { withCredentials: true },
    );
  }

  suspendUser(userId: number, payload: SuspendUserPayload): Observable<UserSuspensionActive> {
    return this.http.post<UserSuspensionActive>(
      `${this.baseUrl}/utilisateurs/${userId}/suspension`,
      payload,
      { withCredentials: true },
    );
  }

  reactivateUser(userId: number): Observable<void> {
    return this.http.post<void>(
      `${this.baseUrl}/utilisateurs/${userId}/reactivation`,
      {},
      { withCredentials: true },
    );
  }

  // ==========================================
  // ANNONCES SIGNALÉES (UC 33)
  // ==========================================

  getReportedListings(filters: ReportedListingsFilters): Observable<ReportedListingsPage> {
    let params = new HttpParams()
      .set('statut', filters.statut)
      .set('page', String(filters.page))
      .set('taillePage', String(filters.pageSize));

    const query = filters.query.trim();
    if (query) {
      params = params.set('recherche', query);
    }

    return this.http.get<ReportedListingsPage>(`${this.baseUrl}/annonces-signalees`, {
      params,
      withCredentials: true,
    });
  }

  getReportedListingDetail(bienId: number): Observable<ReportedListingDetail> {
    return this.http.get<ReportedListingDetail>(`${this.baseUrl}/annonces-signalees/${bienId}`, {
      withCredentials: true,
    });
  }

  removeListing(bienId: number, motif: string): Observable<ModerationDecision> {
    return this.http.post<ModerationDecision>(
      `${this.baseUrl}/annonces-signalees/${bienId}/retirer`,
      { motif },
      { withCredentials: true },
    );
  }

  // ==========================================
  // AVIS SIGNALÉS (UC 34)
  // ==========================================

  getReportedReviews(filters: ReportedReviewsFilters): Observable<ReportedReviewsPage> {
    let params = new HttpParams()
      .set('statut', filters.statut)
      .set('page', String(filters.page))
      .set('taillePage', String(filters.pageSize));

    const query = filters.query.trim();
    if (query) {
      params = params.set('recherche', query);
    }

    return this.http.get<ReportedReviewsPage>(`${this.baseUrl}/avis-signales`, {
      params,
      withCredentials: true,
    });
  }

  getReportedReviewDetail(avisId: number): Observable<ReportedReviewDetail> {
    return this.http.get<ReportedReviewDetail>(`${this.baseUrl}/avis-signales/${avisId}`, {
      withCredentials: true,
    });
  }

  deleteReview(avisId: number, motif: string): Observable<DeleteReviewResult> {
    return this.http.post<DeleteReviewResult>(
      `${this.baseUrl}/avis-signales/${avisId}/supprimer`,
      { motif },
      { withCredentials: true },
    );
  }
}

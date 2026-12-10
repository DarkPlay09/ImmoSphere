import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../../environments/environments';
import type {
  AdminCounters,
  AdminDashboard,
  AdminFaqFilters,
  AdminFaqPage,
  AdminFaqPayload,
  AdminFaqQuestion,
  ProRequestDecision,
  ProRequestDetail,
  ProRequestsFilters,
  ProRequestsPage,
  ProRequestType,
  TermsContents,
  TermsState,
  TermsVersion,
} from '../models/admin-content.model';

/**
 * Appels HTTP des demandes pro (UC 39), de la FAQ (UC 38), des conditions d'utilisation (UC 36)
 * et du tableau de bord. Toutes les requêtes envoient le cookie de session (`withCredentials: true`).
 */
@Injectable({ providedIn: 'root' })
export class AdminContentApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/api/admin`;
  private readonly options = { withCredentials: true };

  getDashboard(): Observable<AdminDashboard> {
    return this.http.get<AdminDashboard>(`${this.baseUrl}/tableau-de-bord`, this.options);
  }

  getCounters(): Observable<AdminCounters> {
    return this.http.get<AdminCounters>(`${this.baseUrl}/compteurs`, this.options);
  }

  // ==========================================
  // DEMANDES PRO (UC 39)
  // ==========================================

  getProRequests(filters: ProRequestsFilters): Observable<ProRequestsPage> {
    const params = withQuery(
      new HttpParams()
        .set('statut', filters.statut)
        .set('page', String(filters.page))
        .set('taillePage', String(filters.pageSize)),
      filters.query,
    );
    return this.http.get<ProRequestsPage>(`${this.baseUrl}/demandes-pro`, { ...this.options, params });
  }

  getProRequest(type: ProRequestType, reference: string): Observable<ProRequestDetail> {
    return this.http.get<ProRequestDetail>(this.requestUrl(type, reference), this.options);
  }

  /** Le justificatif est lu en blob avec la session : il n'a jamais d'URL publique. */
  getSupportingDocument(type: ProRequestType, reference: string, documentId: number): Observable<Blob> {
    return this.http.get(`${this.requestUrl(type, reference)}/justificatifs/${documentId}`, {
      ...this.options,
      responseType: 'blob',
    });
  }

  acceptProRequest(type: ProRequestType, reference: string): Observable<ProRequestDecision> {
    return this.http.post<ProRequestDecision>(`${this.requestUrl(type, reference)}/accepter`, {}, this.options);
  }

  rejectProRequest(type: ProRequestType, reference: string, motif: string): Observable<ProRequestDecision> {
    return this.http.post<ProRequestDecision>(`${this.requestUrl(type, reference)}/refuser`, { motif }, this.options);
  }

  // ==========================================
  // FAQ (UC 38)
  // ==========================================

  getFaq(filters: AdminFaqFilters): Observable<AdminFaqPage> {
    let params = withQuery(
      new HttpParams().set('page', String(filters.page)).set('taillePage', String(filters.pageSize)),
      filters.query,
    );
    if (filters.categorie) {
      params = params.set('categorie', filters.categorie);
    }
    return this.http.get<AdminFaqPage>(`${this.baseUrl}/faq`, { ...this.options, params });
  }

  createFaq(payload: AdminFaqPayload): Observable<AdminFaqQuestion> {
    return this.http.post<AdminFaqQuestion>(`${this.baseUrl}/faq`, payload, this.options);
  }

  updateFaq(id: number, payload: AdminFaqPayload): Observable<AdminFaqQuestion> {
    return this.http.put<AdminFaqQuestion>(`${this.baseUrl}/faq/${id}`, payload, this.options);
  }

  deleteFaq(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/faq/${id}`, this.options);
  }

  // ==========================================
  // CONDITIONS D'UTILISATION (UC 36)
  // ==========================================

  getTerms(): Observable<TermsState> {
    return this.http.get<TermsState>(`${this.baseUrl}/conditions-utilisation`, this.options);
  }

  saveTermsDraft(contenus: TermsContents): Observable<TermsVersion> {
    return this.http.put<TermsVersion>(`${this.baseUrl}/conditions-utilisation/brouillon`, { contenus }, this.options);
  }

  publishTerms(): Observable<TermsVersion> {
    return this.http.post<TermsVersion>(`${this.baseUrl}/conditions-utilisation/publier`, {}, this.options);
  }

  private requestUrl(type: ProRequestType, reference: string): string {
    return `${this.baseUrl}/demandes-pro/${type}/${encodeURIComponent(reference)}`;
  }
}

function withQuery(params: HttpParams, query: string): HttpParams {
  const trimmed = query.trim();
  return trimmed ? params.set('recherche', trimmed) : params;
}

import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../../environments/environments';
import type {
  AdminAccessProfile,
  AdminAccount,
  AdminAccountsPage,
  AdminCandidate,
  AdminListFilters,
} from '../models/admin.model';

/**
 * Appels HTTP de l'espace administrateur (`/api/admin/...`).
 * Toutes les requêtes envoient le cookie de session (`withCredentials: true`).
 */
@Injectable({ providedIn: 'root' })
export class AdminApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/api/admin`;

  getAccess(): Observable<AdminAccessProfile> {
    return this.http.get<AdminAccessProfile>(`${this.baseUrl}/acces`, {
      withCredentials: true,
    });
  }

  getAdministrators(filters: AdminListFilters): Observable<AdminAccountsPage> {
    let params = new HttpParams()
      .set('page', String(filters.page))
      .set('taillePage', String(filters.pageSize));

    const query = filters.query.trim();
    if (query) {
      params = params.set('recherche', query);
    }

    return this.http.get<AdminAccountsPage>(`${this.baseUrl}/administrateurs`, {
      params,
      withCredentials: true,
    });
  }

  searchCandidates(query: string, limit = 10): Observable<AdminCandidate[]> {
    const params = new HttpParams()
      .set('recherche', query.trim())
      .set('limite', String(limit));

    return this.http.get<AdminCandidate[]>(`${this.baseUrl}/administrateurs/candidats`, {
      params,
      withCredentials: true,
    });
  }

  grantAdministrator(userId: number): Observable<AdminAccount> {
    return this.http.post<AdminAccount>(
      `${this.baseUrl}/administrateurs`,
      { utilisateurId: userId },
      { withCredentials: true },
    );
  }

  revokeAdministrator(userId: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/administrateurs/${userId}`, {
      withCredentials: true,
    });
  }
}

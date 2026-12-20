import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../../environments/environments';
import type { AdminListingsFilters, AdminListingsPage } from '../models/admin-listings.model';
import type { ModerationDecision } from '../models/admin-moderation.model';

/**
 * Appels HTTP de la vue administrateur « Toutes les annonces » (KAN-450).
 * Toutes les requêtes envoient le cookie de session (`withCredentials: true`).
 */
@Injectable({ providedIn: 'root' })
export class AdminListingsApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/api/admin/annonces`;

  getListings(filters: AdminListingsFilters): Observable<AdminListingsPage> {
    let params = new HttpParams()
      .set('etat', filters.etat)
      .set('signalement', filters.signalement)
      .set('page', String(filters.page))
      .set('taillePage', String(filters.pageSize));

    const query = filters.query.trim();
    if (query) {
      params = params.set('recherche', query);
    }

    if (filters.agenceId !== null) {
      params = params.set('agenceId', String(filters.agenceId));
    }

    return this.http.get<AdminListingsPage>(this.baseUrl, {
      params,
      withCredentials: true,
    });
  }

  deleteListing(bienId: number, motif?: string): Observable<ModerationDecision> {
    const trimmed = motif?.trim();
    return this.http.delete<ModerationDecision>(`${this.baseUrl}/${bienId}`, {
      body: trimmed ? { motif: trimmed } : null,
      withCredentials: true,
    });
  }
}

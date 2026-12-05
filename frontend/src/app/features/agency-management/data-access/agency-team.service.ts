import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../../environments/environments';
import { AgencyTeamFilters, AgencyTeamMember } from '../models/agency-team.model';

/**
 * Équipe de l'agence du gestionnaire connecté (UC26, US 26.2). Aucun identifiant d'agence n'est envoyé :
 * l'API la déduit de la session. Les erreurs HTTP sont propagées.
 */
@Injectable({ providedIn: 'root' })
export class AgencyTeamService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/api/gestion/agence/equipe`;

  getTeam(filters: AgencyTeamFilters): Observable<AgencyTeamMember[]> {
    let params = new HttpParams();
    const query = filters.query.trim();
    if (query) {
      params = params.set('q', query);
    }
    if (filters.role) {
      params = params.set('role', filters.role);
    }

    return this.http.get<AgencyTeamMember[]>(this.apiUrl, {
      params,
      withCredentials: environment.authSessionCookiesEnabled,
    });
  }
}

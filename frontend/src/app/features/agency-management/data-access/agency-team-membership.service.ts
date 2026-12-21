import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../../environments/environments';
import { AgencyTeamCandidate } from '../models/agency-team-membership.model';
import { AgencyTeamMember } from '../models/agency-team.model';

/**
 * Ajout d'un professionnel existant à l'équipe, retrait d'un agent et définition d'un gestionnaire (UC27). L'agence est déduite de la session
 * par l'API ; les erreurs HTTP sont propagées.
 */
@Injectable({ providedIn: 'root' })
export class AgencyTeamMembershipService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/api/gestion/agence/equipe`;
  private readonly options = { withCredentials: environment.authSessionCookiesEnabled };

  findCandidate(email: string): Observable<AgencyTeamCandidate> {
    return this.http.get<AgencyTeamCandidate>(`${this.apiUrl}/candidat`, {
      ...this.options,
      params: new HttpParams().set('email', email),
    });
  }

  addAgent(email: string): Observable<AgencyTeamMember> {
    return this.http.post<AgencyTeamMember>(this.apiUrl, { email }, this.options);
  }

  removeAgent(agentId: number): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/${agentId}`, this.options);
  }

  /** Définit l'agent comme gestionnaire (US 27.3) et renvoie sa ligne de l'équipe avec son nouveau rôle. */
  promoteToManager(agentId: number): Observable<AgencyTeamMember> {
    return this.http.post<AgencyTeamMember>(`${this.apiUrl}/${agentId}/gestionnaire`, null, this.options);
  }

  /** Retire le rôle de gestionnaire d'un autre gestionnaire (N4 / D1) en le gardant comme agent simple. */
  demoteManager(agentId: number): Observable<AgencyTeamMember> {
    return this.http.delete<AgencyTeamMember>(`${this.apiUrl}/${agentId}/gestionnaire`, this.options);
  }
}

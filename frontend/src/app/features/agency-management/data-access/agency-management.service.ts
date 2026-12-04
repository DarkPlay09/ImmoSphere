import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../../environments/environments';
import { AgencyProfile, AgencyProfileRequest } from '../models/agency-profile.model';

/**
 * Profil de l'agence de l'agent gestionnaire connecté (UC26). Aucun identifiant d'agence n'est envoyé :
 * l'API la déduit de la session. Les erreurs HTTP (400, 401, 403, 404, réseau) sont propagées.
 */
@Injectable({ providedIn: 'root' })
export class AgencyManagementService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/api/gestion/agence`;
  private readonly options = { withCredentials: environment.authSessionCookiesEnabled };

  getProfile(): Observable<AgencyProfile> {
    return this.http.get<AgencyProfile>(this.apiUrl, this.options);
  }

  updateProfile(request: AgencyProfileRequest): Observable<AgencyProfile> {
    return this.http.put<AgencyProfile>(this.apiUrl, request, this.options);
  }

  replaceLogo(file: File): Observable<AgencyProfile> {
    const body = new FormData();
    body.append('fichier', file);
    return this.http.put<AgencyProfile>(`${this.apiUrl}/logo`, body, this.options);
  }

  deleteLogo(): Observable<AgencyProfile> {
    return this.http.delete<AgencyProfile>(`${this.apiUrl}/logo`, this.options);
  }
}

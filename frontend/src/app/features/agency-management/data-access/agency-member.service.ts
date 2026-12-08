import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../../environments/environments';
import { AgencyMemberProfile } from '../models/agency-member-profile.model';

/**
 * Profil de l'agent connecté dans l'espace agence (US 26.10). Aucun identifiant n'est envoyé : l'API le déduit
 * de la session. Les erreurs HTTP (401, 404, réseau) sont propagées.
 */
@Injectable({ providedIn: 'root' })
export class AgencyMemberService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/api/gestion/agence/mon-profil`;
  private readonly options = { withCredentials: environment.authSessionCookiesEnabled };

  getProfile(): Observable<AgencyMemberProfile> {
    return this.http.get<AgencyMemberProfile>(this.apiUrl, this.options);
  }
}

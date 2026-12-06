import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../../environments/environments';
import { AgencyDashboard } from '../models/agency-dashboard.model';

/** Tableau de bord de l'agence du gestionnaire connecté (US 26.9) ; l'agence est toujours déduite de la session. */
@Injectable({ providedIn: 'root' })
export class AgencyDashboardService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/api/gestion/agence/tableau-de-bord`;

  getDashboard(): Observable<AgencyDashboard> {
    return this.http.get<AgencyDashboard>(this.apiUrl, {
      withCredentials: environment.authSessionCookiesEnabled,
    });
  }
}

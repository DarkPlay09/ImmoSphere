import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../../environments/environments';
import { AgencyAvailablePlan, AgencySubscription } from '../models/agency-subscription.model';

/** Abonnement de l'agence du gestionnaire connecté (UC26, US 26.7 + UC24). */
@Injectable({ providedIn: 'root' })
export class AgencySubscriptionService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/api/gestion/agence/abonnement`;
  private readonly options = { withCredentials: environment.authSessionCookiesEnabled };

  getSubscription(): Observable<AgencySubscription> {
    return this.http.get<AgencySubscription>(this.apiUrl, this.options);
  }

  getPlans(): Observable<AgencyAvailablePlan[]> {
    return this.http.get<AgencyAvailablePlan[]>(`${this.apiUrl}/formules`, this.options);
  }

  cancelSubscription(): Observable<AgencySubscription> {
    return this.http.post<AgencySubscription>(`${this.apiUrl}/resiliation`, {}, this.options);
  }
}

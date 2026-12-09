import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, of } from 'rxjs';

import { environment } from '../../../../../environments/environments';
import { SubscriptionApi } from '../../agency-management/data-access/agency-subscription.service';
import {
  AccountSubscriptionStatus,
  AgencyPlansCatalogue,
  AgencySubscription,
} from '../../agency-management/models/agency-subscription.model';

/**
 * Abonnement Premium du propriétaire particulier (`/api/abonnement`, A5) et lecture du statut des
 * fonctionnalités Premium (`/api/abonnement/statut`, A4) pour tout compte connecté.
 */
@Injectable({ providedIn: 'root' })
export class PersonalSubscriptionService implements SubscriptionApi {
  private readonly http = inject(HttpClient, { optional: true });
  private readonly apiUrl = `${environment.apiUrl}/api/abonnement`;
  private readonly options = { withCredentials: environment.authSessionCookiesEnabled };

  getAccountStatus(): Observable<AccountSubscriptionStatus | null> {
    if (!this.http) {
      return of(null);
    }
    return this.http.get<AccountSubscriptionStatus>(`${this.apiUrl}/statut`, this.options);
  }

  getSubscription(): Observable<AgencySubscription> {
    return this.requireHttp().get<AgencySubscription>(this.apiUrl, this.options);
  }

  getPlans(): Observable<AgencyPlansCatalogue> {
    return this.requireHttp().get<AgencyPlansCatalogue>(`${this.apiUrl}/formules`, this.options);
  }

  cancelSubscription(): Observable<AgencySubscription> {
    return this.requireHttp().post<AgencySubscription>(`${this.apiUrl}/resiliation`, {}, this.options);
  }

  subscribe(planId: number, simulateDecline: boolean): Observable<AgencySubscription> {
    return this.requireHttp().post<AgencySubscription>(
      `${this.apiUrl}/souscription`,
      { planId, simulateDecline },
      this.options,
    );
  }

  renew(simulateDecline: boolean): Observable<AgencySubscription> {
    return this.requireHttp().post<AgencySubscription>(
      `${this.apiUrl}/renouvellement`,
      { simulateDecline },
      this.options,
    );
  }

  private requireHttp(): HttpClient {
    if (!this.http) {
      throw new Error('HttpClient is required for personal subscription operations.');
    }
    return this.http;
  }
}

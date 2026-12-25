import { HttpClient } from '@angular/common/http';
import { Injectable, InjectionToken, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../../environments/environments';
import { AgencyPlansCatalogue, AgencySubscription } from '../models/agency-subscription.model';

export type CheckoutResult = AgencySubscription | { checkoutUrl: string };

/** Contrat commun aux espaces d'abonnement (agence et propriétaire particulier). */
export interface SubscriptionApi {
  getSubscription(): Observable<AgencySubscription>;
  getPlans(): Observable<AgencyPlansCatalogue>;
  cancelSubscription(): Observable<AgencySubscription>;
  subscribe(planId: number, simulateDecline: boolean): Observable<CheckoutResult>;
  renew(simulateDecline: boolean): Observable<CheckoutResult>;
}

/**
 * Abonnement de l'agence du gestionnaire connecté (UC26, US 26.7 + UC24) : consultation, formules, résiliation,
 * souscription et renouvellement. Stripe Checkout en mode test : aucune donnée bancaire n'est envoyée.
 */
@Injectable({ providedIn: 'root' })
export class AgencySubscriptionService implements SubscriptionApi {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/api/gestion/agence/abonnement`;
  private readonly options = { withCredentials: environment.authSessionCookiesEnabled };

  getSubscription(): Observable<AgencySubscription> {
    return this.http.get<AgencySubscription>(this.apiUrl, this.options);
  }

  getPlans(): Observable<AgencyPlansCatalogue> {
    return this.http.get<AgencyPlansCatalogue>(`${this.apiUrl}/formules`, this.options);
  }

  cancelSubscription(): Observable<AgencySubscription> {
    return this.http.post<AgencySubscription>(`${this.apiUrl}/resiliation`, {}, this.options);
  }

  subscribe(planId: number, simulateDecline: boolean): Observable<CheckoutResult> {
    return this.http.post<CheckoutResult>(`${this.apiUrl}/souscription`, { planId, simulateDecline }, this.options);
  }

  renew(simulateDecline: boolean): Observable<CheckoutResult> {
    return this.http.post<CheckoutResult>(`${this.apiUrl}/renouvellement`, { simulateDecline }, this.options);
  }
}

/** Source d'API d'abonnement réutilisée par les modales et la page ; par défaut celle de l'agence. */
export const SUBSCRIPTION_API = new InjectionToken<SubscriptionApi>('SUBSCRIPTION_API', {
  providedIn: 'root',
  factory: () => inject(AgencySubscriptionService),
});

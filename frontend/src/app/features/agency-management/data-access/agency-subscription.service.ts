import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../../environments/environments';
import { AgencySubscription } from '../models/agency-subscription.model';

/** Abonnement de l'agence du gestionnaire connecté (UC26, US 26.7), en consultation seule. */
@Injectable({ providedIn: 'root' })
export class AgencySubscriptionService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/api/gestion/agence/abonnement`;

  getSubscription(): Observable<AgencySubscription> {
    return this.http.get<AgencySubscription>(this.apiUrl, {
      withCredentials: environment.authSessionCookiesEnabled,
    });
  }
}

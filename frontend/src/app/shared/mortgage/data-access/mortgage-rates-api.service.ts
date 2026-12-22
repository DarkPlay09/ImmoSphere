import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../../environments/environments';

import { MortgageRatesResponse } from '../models/mortgage-rate.model';

/**
 * Service responsable de la récupération des taux
 * hypothécaires auprès de l'API ImmoSphere.
 */
@Injectable({
  providedIn: 'root',
})
export class MortgageRatesApiService {
  private readonly http = inject(HttpClient);

  private readonly apiUrl = `${environment.apiUrl}/api/mortgage-rates`;

  /**
   * Récupère les derniers taux hypothécaires disponibles.
   *
   * Les erreurs HTTP sont propagées afin que le composant
   * puisse afficher l'état correspondant.
   */
  getRates(): Observable<MortgageRatesResponse> {
    return this.http.get<MortgageRatesResponse>(this.apiUrl);
  }
}

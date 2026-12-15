import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';

import { environment } from '../../../../../environments/environments';

import type {
  AcquisitionSimulationInput,
  AcquisitionSimulationResult,
} from '../models/acquisition-simulation.model';

@Injectable({
  providedIn: 'root',
})
export class AcquisitionSimulationApiService {
  private readonly http = inject(HttpClient);

  private readonly baseUrl = `${environment.apiUrl}/api/acquisition-simulation`;

  calculate(input: AcquisitionSimulationInput) {
    return this.http.get<AcquisitionSimulationResult>(this.baseUrl, {
      params: {
        purchasePrice: input.purchasePrice,
        region: input.region,
        eligibleForReducedRegime: input.eligibleForReducedRegime,
        referenceDate: input.referenceDate,
      },
    });
  }
}

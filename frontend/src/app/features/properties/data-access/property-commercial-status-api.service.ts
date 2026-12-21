import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';

import { environment } from '../../../../../environments/environments';

import type {
  CommercialStatusResponse,
  ChangeCommercialStatusRequest,
  ChangeCommercialStatusResponse,
  MyCommercialProperty
} from './property-commercial-status.model';

@Injectable({
  providedIn: 'root',
})
export class PropertyCommercialStatusApiService {
  private readonly http = inject(HttpClient);

  private readonly baseUrl = `${environment.apiUrl}/api/biens`;

  getStatus(propertyId: number) {
    return this.http.get<CommercialStatusResponse>(
      `${this.baseUrl}/${propertyId}/etat-commercial`,
      {
        withCredentials: true,
      },
    );
  }

  updateStatus(propertyId: number, request: ChangeCommercialStatusRequest) {
    return this.http.put<ChangeCommercialStatusResponse>(
      `${this.baseUrl}/${propertyId}/etat-commercial`,
      request,
      {
        withCredentials: true,
      },
    );
  }

  getMyProperties() {
    return this.http.get<MyCommercialProperty[]>(`${this.baseUrl}/mes-etats-commerciaux`, {
      withCredentials: true,
    });
  }

  deleteProperty(propertyId: number, draft: boolean) {
    const suffix = draft ? '/brouillon' : '';
    return this.http.delete<void>(`${this.baseUrl}/${propertyId}${suffix}`, {
      withCredentials: true,
    });
  }
}

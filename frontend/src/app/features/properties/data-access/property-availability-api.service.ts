import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';

import { environment } from '../../../../../environments/environments';

import type {
  AvailabilitySlot,
  CreateAvailabilityRequest,
  PropertyAvailability,
} from './property-availability.model';

@Injectable({
  providedIn: 'root',
})
export class PropertyAvailabilityApiService {
  private readonly http = inject(HttpClient);

  private readonly baseUrl = `${environment.apiUrl}/api/biens`;

  getCalendar(propertyId: number, dateDebut: string, dateFin: string) {
    return this.http.get<PropertyAvailability>(
      `${this.baseUrl}/${propertyId}/disponibilites/gestion`,
      {
        withCredentials: true,
        params: {
          dateDebut,
          dateFin,
        },
      },
    );
  }

  createSlot(propertyId: number, request: CreateAvailabilityRequest) {
    return this.http.post<AvailabilitySlot>(
      `${this.baseUrl}/${propertyId}/disponibilites/gestion`,
      request,
      {
        withCredentials: true,
      },
    );
  }

  updateSlot(propertyId: number, slotId: number, request: CreateAvailabilityRequest) {
    return this.http.put<AvailabilitySlot>(
      `${this.baseUrl}/${propertyId}/disponibilites/gestion/${slotId}`,
      request,
      {
        withCredentials: true,
      },
    );
  }

  deleteSlot(propertyId: number, slotId: number) {
    return this.http.delete<void>(
      `${this.baseUrl}/${propertyId}/disponibilites/gestion/${slotId}`,
      {
        withCredentials: true,
      },
    );
  }
}

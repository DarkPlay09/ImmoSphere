import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';

import { environment } from '../../../../../environments/environments';

import type { AppointmentResponse } from '../models/appointment.model';

@Injectable({
  providedIn: 'root',
})
export class AppointmentsApiService {
  private readonly http = inject(HttpClient);

  private readonly baseUrl = `${environment.apiUrl}/api/rendez-vous`;

  getMyAppointments(upcomingOnly = true) {
    return this.http.get<AppointmentResponse[]>(`${this.baseUrl}/mes-demandes`, {
      withCredentials: true,
      params: {
        aVenir: upcomingOnly,
      },
    });
  }

  getReceivedAppointments(upcomingOnly = true) {
    return this.http.get<AppointmentResponse[]>(`${this.baseUrl}/recus`, {
      withCredentials: true,
      params: {
        aVenir: upcomingOnly,
      },
    });
  }
}

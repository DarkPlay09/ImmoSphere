import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';

import { environment } from '../../../../../environments/environments';

import type { AppointmentResponse } from '../models/appointment.model';

import type {
  AppointmentModification,
  AppointmentModificationConsultation,
} from '../models/appointment-modification.model';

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

  getModifications(appointmentId: number) {
    return this.http.get<AppointmentModificationConsultation[]>(
      `${this.baseUrl}/${appointmentId}/modifications`,
      {
        withCredentials: true,
      },
    );
  }

  proposeModification(appointmentId: number, nouvelleDisponibiliteId: number) {
    return this.http.post<AppointmentModification>(
      `${this.baseUrl}/${appointmentId}/modifications`,
      {
        nouvelleDisponibiliteId,
      },
      {
        withCredentials: true,
      },
    );
  }

  acceptModification(appointmentId: number, modificationId: number) {
    return this.http.put<void>(
      `${this.baseUrl}/${appointmentId}/modifications/${modificationId}/accepter`,
      null,
      {
        withCredentials: true,
      },
    );
  }

  refuseModification(appointmentId: number, modificationId: number) {
    return this.http.put<void>(
      `${this.baseUrl}/${appointmentId}/modifications/${modificationId}/refuser`,
      null,
      {
        withCredentials: true,
      },
    );
  }

  cancelAppointment(
    appointmentId: number,
    motif: string | null = null,
  ) {
    return this.http.put<void>(
      `${this.baseUrl}/${appointmentId}/annuler`,
      {
        motif,
      },
      {
        withCredentials: true,
      },
    );
  }
}

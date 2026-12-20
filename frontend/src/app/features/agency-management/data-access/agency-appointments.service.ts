import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../../environments/environments';
import {
  AgencyAppointmentTab,
  AgencyAppointmentsFilters,
  AgencyAppointmentsPage,
} from '../models/agency-appointments.model';

/** Nombre de lignes par page dans le tableau des rendez-vous (maquette 336:4110). */
export const AGENCY_APPOINTMENTS_PAGE_SIZE = 10;

/** Nombre maximal de demandes prioritaires chargées dans la section du haut. */
export const AGENCY_APPOINTMENTS_PENDING_LIMIT = 50;

export interface AgencyAppointmentsQueryOverrides {
  tab?: AgencyAppointmentTab | null;
  page?: number;
  pageSize?: number;
}

/**
 * Demandes de visite et rendez-vous de l'agence du gestionnaire connecté (UC26, US 26.4 et 26.5).
 * L'agence est toujours déduite de la session. Les actions accepter/refuser réutilisent les points
 * de terminaison existants (UC11) sans élargir leurs autorisations.
 */
@Injectable({ providedIn: 'root' })
export class AgencyAppointmentsService {
  private readonly http = inject(HttpClient);
  private readonly agencyApiUrl = `${environment.apiUrl}/api/gestion/agence/rendez-vous`;
  private readonly appointmentApiUrl = `${environment.apiUrl}/api/rendez-vous`;

  getAppointments(
    filters: AgencyAppointmentsFilters,
    overrides?: AgencyAppointmentsQueryOverrides,
  ): Observable<AgencyAppointmentsPage> {
    return this.http.get<AgencyAppointmentsPage>(this.agencyApiUrl, {
      params: toParams(filters, overrides),
      withCredentials: environment.authSessionCookiesEnabled,
    });
  }

  acceptAppointment(appointmentId: number): Observable<void> {
    return this.http.put<void>(`${this.appointmentApiUrl}/${appointmentId}/accepter`, null, {
      withCredentials: environment.authSessionCookiesEnabled,
    });
  }

  refuseAppointment(appointmentId: number): Observable<void> {
    return this.http.put<void>(`${this.appointmentApiUrl}/${appointmentId}/refuser`, null, {
      withCredentials: environment.authSessionCookiesEnabled,
    });
  }
}

function toParams(
  filters: AgencyAppointmentsFilters,
  overrides?: AgencyAppointmentsQueryOverrides,
): HttpParams {
  const values: Record<string, string | number | null> = {
    q: filters.query.trim() || null,
    statut: overrides && 'tab' in overrides ? (overrides.tab ?? null) : filters.tab,
    agent: filters.agentId,
    bien: filters.propertyId,
    periode: filters.period,
    page: overrides?.page ?? filters.page,
    pageSize: overrides?.pageSize ?? AGENCY_APPOINTMENTS_PAGE_SIZE,
  };

  return Object.entries(values).reduce(
    (params, [key, value]) => (value === null ? params : params.set(key, value)),
    new HttpParams(),
  );
}

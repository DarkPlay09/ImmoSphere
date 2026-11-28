import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../../environments/environments';

import {
  CreneauVisiteResponseDto,
  CreationRendezVousRequestDto,
  CreationRendezVousResponseDto,
  RendezVousResponseDto,
} from './property-appointment.model';

const BIENS_API_URL = `${environment.apiUrl}/api/biens`;

const RENDEZ_VOUS_API_URL = `${environment.apiUrl}/api/rendez-vous`;

@Injectable({
  providedIn: 'root',
})
export class PropertyAppointmentApiService {
  private readonly http = inject(HttpClient);

  // ==========================================
  // DISPONIBILITÉS D'UN BIEN
  // ==========================================

  getDisponibilites(bienId: number): Observable<CreneauVisiteResponseDto[]> {
    return this.http.get<CreneauVisiteResponseDto[]>(`${BIENS_API_URL}/${bienId}/disponibilites`);
  }

  // ==========================================
  // CRÉATION D'UNE DEMANDE DE VISITE
  // ==========================================

  createAppointment(
    request: CreationRendezVousRequestDto,
  ): Observable<CreationRendezVousResponseDto> {
    return this.http.post<CreationRendezVousResponseDto>(RENDEZ_VOUS_API_URL, request, {
      withCredentials: true,
    });
  }

  // ==========================================
  // RENDEZ-VOUS DE L'UTILISATEUR CONNECTÉ
  // ==========================================

  getMyAppointments(): Observable<RendezVousResponseDto[]> {
    return this.http.get<RendezVousResponseDto[]>(`${RENDEZ_VOUS_API_URL}/mes-demandes`, {
      withCredentials: true,
    });
  }
}

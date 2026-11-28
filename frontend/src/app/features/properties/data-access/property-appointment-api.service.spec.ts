import { TestBed } from '@angular/core/testing';

import { provideHttpClient } from '@angular/common/http';

import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';

import { environment } from '../../../../../environments/environments';

import { PropertyAppointmentApiService } from './property-appointment-api.service';

import {
  CreneauVisiteResponseDto,
  CreationRendezVousRequestDto,
  CreationRendezVousResponseDto,
  RendezVousResponseDto,
} from './property-appointment.model';

describe('PropertyAppointmentApiService', () => {
  let service: PropertyAppointmentApiService;
  let httpTestingController: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(PropertyAppointmentApiService);

    httpTestingController = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpTestingController.verify();
  });

  // ==========================================
  // RÉCUPÉRATION DES DISPONIBILITÉS
  // ==========================================

  it('récupère les disponibilités d’un bien', () => {
    const expectedResponse: CreneauVisiteResponseDto[] = [
      {
        id: 12,
        date: '2026-12-01',
        heure: '14:30:00',
        dureeMinutes: 45,
      },
      {
        id: 13,
        date: '2026-12-01',
        heure: '16:00:00',
        dureeMinutes: 30,
      },
    ];

    service.getDisponibilites(5).subscribe((response) => {
      expect(response).toEqual(expectedResponse);
    });

    const request = httpTestingController.expectOne(
      `${environment.apiUrl}/api/biens/5/disponibilites`,
    );

    expect(request.request.method).toBe('GET');

    request.flush(expectedResponse);
  });

  it('retourne un tableau vide si aucun créneau n’est disponible', () => {
    service.getDisponibilites(5).subscribe((response) => {
      expect(response).toEqual([]);
    });

    const request = httpTestingController.expectOne(
      `${environment.apiUrl}/api/biens/5/disponibilites`,
    );

    request.flush([]);
  });

  // ==========================================
  // CRÉATION D'UN RENDEZ-VOUS
  // ==========================================

  it('crée une demande de rendez-vous', () => {
    const body: CreationRendezVousRequestDto = {
      bienId: 5,
      disponibiliteId: 12,
    };

    const expectedResponse: CreationRendezVousResponseDto = {
      id: 42,
      statut: 'Proposé',
    };

    service.createAppointment(body).subscribe((response) => {
      expect(response).toEqual(expectedResponse);
    });

    const request = httpTestingController.expectOne(`${environment.apiUrl}/api/rendez-vous`);

    expect(request.request.method).toBe('POST');

    expect(request.request.body).toEqual(body);

    expect(request.request.withCredentials).toBe(true);

    request.flush(expectedResponse, {
      status: 201,
      statusText: 'Created',
    });
  });

  // ==========================================
  // CRÉNEAU INDISPONIBLE
  // ==========================================

  it('propage une erreur si le créneau est déjà réservé', () => {
    service
      .createAppointment({
        bienId: 5,
        disponibiliteId: 12,
      })
      .subscribe({
        next: () => {
          throw new Error('Une erreur HTTP 409 était attendue');
        },
        error: (error) => {
          expect(error.status).toBe(409);
          expect(error.error.code).toBe('slot_unavailable');
        },
      });

    const request = httpTestingController.expectOne(`${environment.apiUrl}/api/rendez-vous`);

    request.flush(
      {
        code: 'slot_unavailable',
        message: 'Ce créneau n’est plus disponible.',
      },
      {
        status: 409,
        statusText: 'Conflict',
      },
    );
  });

  // ==========================================
  // RENDEZ-VOUS DE L'UTILISATEUR
  // ==========================================

  it('récupère les rendez-vous de l’utilisateur connecté', () => {
    const expectedResponse: RendezVousResponseDto[] = [
      {
        id: 42,
        bienId: 5,
        titreBien: 'Appartement lumineux',
        disponibiliteId: 12,
        dateHeureUtc: '2026-12-01T13:30:00Z',
        dureeMinutes: 45,
        statut: 'Proposé',
        prenomDemandeur: null,
        nomDemandeur: null,
      },
    ];

    service.getMyAppointments().subscribe((response) => {
      expect(response).toEqual(expectedResponse);
    });

    const request = httpTestingController.expectOne(
      `${environment.apiUrl}/api/rendez-vous/mes-demandes`,
    );

    expect(request.request.method).toBe('GET');

    expect(request.request.withCredentials).toBe(true);

    request.flush(expectedResponse);
  });
});

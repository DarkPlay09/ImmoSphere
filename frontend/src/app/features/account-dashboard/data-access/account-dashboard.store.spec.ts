import { computed, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';

import { of, Subject, throwError } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';

import {
  AuthSessionService,
  type AuthenticatedUser,
} from '../../auth/data-access/auth-session.service';

import { AppointmentsApiService } from '../../appointments/data-access/appointments-api.service';

import type { AppointmentResponse } from '../../appointments/models/appointment.model';

import { PropertyCommercialStatusApiService } from '../../properties/data-access/property-commercial-status-api.service';

import type { MyCommercialProperty } from '../../properties/data-access/property-commercial-status.model';

import { AccountDashboardStore } from './account-dashboard.store';

function buildAppointment(id: number, days: number, statut = 'Accepté'): AppointmentResponse {
  return {
    id,
    bienId: id,
    titreBien: `Bien ${id}`,
    disponibiliteId: id,
    dateHeureUtc: new Date(Date.now() + days * 86_400_000).toISOString(),
    dureeMinutes: 30,
    statut,
    prenomDemandeur: 'Client',
    nomDemandeur: 'Test',
    prenomAnnonceur: 'Annonceur',
    nomAnnonceur: 'Test',
    imagePrincipale: null,
    typeBien: 'Maison',
    localite: 'Liège',
    codePostal: '4000',
    rue: null,
    numero: null,
    modificationEnAttente: false,
  };
}

function buildProperty(
  id: number,
  statutPublication: MyCommercialProperty['statutPublication'],
): MyCommercialProperty {
  return {
    id,
    titre: `Bien ${id}`,
    prix: 250000,
    localite: 'Liège',
    typeTransaction: 'Vente',
    statutPublication,
    etatCommercial: null,
    dateFinOption: null,
    imagePrincipale: null,
  };
}

describe('AccountDashboardStore', () => {
  let store: AccountDashboardStore;

  const user = signal<AuthenticatedUser | null>(null);

  const sessionMock = {
    user,
    isAuthenticated: computed(() => user() !== null),
  };

  const appointmentsApiMock = {
    getMyAppointments: vi.fn(),
    getReceivedAppointments: vi.fn(),
  };

  const propertiesApiMock = {
    getMyProperties: vi.fn(),
  };

  function connect(userId = 'user-1'): void {
    user.set({
      id: userId,
      email: `${userId}@example.be`,
      givenName: 'Loick',
    });

    TestBed.tick();
  }

  beforeEach(() => {
    vi.resetAllMocks();

    user.set(null);

    appointmentsApiMock.getMyAppointments.mockReturnValue(
      of([
        buildAppointment(1, 3),
        buildAppointment(2, 1, 'Proposé'),
        buildAppointment(3, -1),
        buildAppointment(4, 2, 'Annulé'),
      ]),
    );

    appointmentsApiMock.getReceivedAppointments.mockReturnValue(of([buildAppointment(5, 2)]));

    propertiesApiMock.getMyProperties.mockReturnValue(
      of([
        buildProperty(1, 'Publiee'),
        buildProperty(2, 'Publiee'),
        buildProperty(3, 'Brouillon'),
        buildProperty(4, 'Retiree'),
        buildProperty(5, 'RetireeParModeration'),
      ]),
    );

    TestBed.configureTestingModule({
      providers: [
        AccountDashboardStore,
        {
          provide: AuthSessionService,
          useValue: sessionMock,
        },
        {
          provide: AppointmentsApiService,
          useValue: appointmentsApiMock,
        },
        {
          provide: PropertyCommercialStatusApiService,
          useValue: propertiesApiMock,
        },
      ],
    });

    store = TestBed.inject(AccountDashboardStore);

    TestBed.tick();
  });

  it('ne charge aucune donnée sans connexion', () => {
    expect(store.appointmentsStatus()).toBe('idle');
    expect(store.propertiesStatus()).toBe('idle');

    expect(appointmentsApiMock.getMyAppointments).not.toHaveBeenCalled();

    expect(propertiesApiMock.getMyProperties).not.toHaveBeenCalled();
  });

  it('récupère le prénom de l’utilisateur connecté', () => {
    connect();

    expect(store.firstName()).toBe('Loick');
  });

  it('charge les rendez-vous et les annonces', () => {
    connect();

    expect(store.appointmentsStatus()).toBe('ready');
    expect(store.propertiesStatus()).toBe('ready');

    expect(appointmentsApiMock.getMyAppointments).toHaveBeenCalledWith(true);

    expect(appointmentsApiMock.getReceivedAppointments).toHaveBeenCalledWith(true);

    expect(propertiesApiMock.getMyProperties).toHaveBeenCalledTimes(1);
  });

  it('exclut les visites passées et annulées', () => {
    connect();

    expect(store.upcomingAppointments().map((item) => item.id)).toEqual([2, 5, 1]);

    expect(store.upcomingCount()).toBe(3);
  });

  it('affiche uniquement les deux prochaines visites', () => {
    connect();

    expect(store.nextAppointments().map((item) => item.id)).toEqual([2, 5]);
  });

  it('calcule les statistiques des rendez-vous', () => {
    connect();

    expect(store.confirmedCount()).toBe(2);
    expect(store.pendingCount()).toBe(1);
    expect(store.sentCount()).toBe(2);
    expect(store.receivedCount()).toBe(1);
  });

  it('évite les rendez-vous en double', () => {
    appointmentsApiMock.getReceivedAppointments.mockReturnValue(of([buildAppointment(1, 3)]));

    connect();

    expect(store.upcomingCount()).toBe(2);
  });

  it('calcule les statistiques des annonces', () => {
    connect();

    expect(store.totalPropertiesCount()).toBe(5);
    expect(store.publishedCount()).toBe(2);
    expect(store.draftCount()).toBe(1);
    expect(store.withdrawnCount()).toBe(2);
  });

  it('conserve les rendez-vous si les annonces échouent', () => {
    propertiesApiMock.getMyProperties.mockReturnValue(throwError(() => new Error('Erreur API')));

    connect();

    expect(store.propertiesStatus()).toBe('error');
    expect(store.appointmentsStatus()).toBe('ready');
    expect(store.upcomingCount()).toBe(3);
  });

  it('conserve les annonces si les rendez-vous échouent', () => {
    appointmentsApiMock.getMyAppointments.mockReturnValue(
      throwError(() => new Error('Erreur API')),
    );

    connect();

    expect(store.appointmentsStatus()).toBe('error');
    expect(store.propertiesStatus()).toBe('ready');
    expect(store.totalPropertiesCount()).toBe(5);
  });

  it('gère un accès interdit aux rendez-vous reçus', () => {
    appointmentsApiMock.getReceivedAppointments.mockReturnValue(
      throwError(() => new HttpErrorResponse({ status: 403 })),
    );

    connect();

    expect(store.appointmentsStatus()).toBe('ready');
    expect(store.receivedCount()).toBe(0);
    expect(store.sentCount()).toBe(2);
  });

  it('permet de recharger les annonces après une erreur', () => {
    propertiesApiMock.getMyProperties
      .mockReturnValueOnce(throwError(() => new Error('Erreur API')))
      .mockReturnValueOnce(of([buildProperty(1, 'Publiee')]));

    connect();

    expect(store.propertiesStatus()).toBe('error');

    store.refreshProperties();

    TestBed.tick();

    expect(store.propertiesStatus()).toBe('ready');
    expect(store.publishedCount()).toBe(1);

    expect(appointmentsApiMock.getMyAppointments).toHaveBeenCalledTimes(1);
  });

  it('vide les données après déconnexion', () => {
    connect();

    user.set(null);

    TestBed.tick();

    expect(store.appointments()).toEqual([]);
    expect(store.properties()).toEqual([]);
    expect(store.appointmentsStatus()).toBe('idle');
    expect(store.propertiesStatus()).toBe('idle');
  });

  it('ignore une ancienne réponse après un changement de compte', () => {
    const response = new Subject<MyCommercialProperty[]>();

    propertiesApiMock.getMyProperties
      .mockReturnValueOnce(response)
      .mockReturnValueOnce(of([buildProperty(8, 'Brouillon')]));

    connect('user-1');

    expect(store.propertiesStatus()).toBe('loading');

    connect('user-2');

    response.next([buildProperty(1, 'Publiee')]);

    response.complete();

    TestBed.tick();

    expect(store.properties().map((item) => item.id)).toEqual([8]);
  });
});

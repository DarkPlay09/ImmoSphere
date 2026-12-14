import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';

import { beforeEach, describe, expect, it, vi } from 'vitest';

import { routes } from '../../../../app.routes';

import type { Appointment } from '../../../appointments/models/appointment.model';

import { AccountDashboardStore } from '../../data-access/account-dashboard.store';
import { AccountDashboardComponent } from './account-dashboard.component';

describe('AccountDashboardComponent', () => {
  let component: AccountDashboardComponent;

  const storeMock = {
    firstName: signal<string | null>('Loick'),
    refreshAppointments: vi.fn(),
    refreshProperties: vi.fn(),
  };

  const appointment: Appointment = {
    id: 1,
    bienId: 2,
    titreBien: 'Maison',
    disponibiliteId: 3,
    dateHeureUtc: '2027-01-15T10:00:00Z',
    dureeMinutes: 30,
    statut: 'Accepté',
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
    direction: 'sent',
  };

  beforeEach(() => {
    vi.clearAllMocks();

    TestBed.configureTestingModule({
      providers: [
        {
          provide: AccountDashboardStore,
          useValue: storeMock,
        },
      ],
    });

    component = TestBed.runInInjectionContext(() => new AccountDashboardComponent());
  });

  it('crée le composant', () => {
    expect(component).toBeTruthy();
  });

  it('ne sélectionne aucun rendez-vous par défaut', () => {
    expect(component.selectedAppointment()).toBeNull();
  });

  it('ouvre le rendez-vous sélectionné', () => {
    component.openAppointment(appointment);

    expect(component.selectedAppointment()).toEqual(appointment);
  });

  it('ferme le drawer du rendez-vous', () => {
    component.openAppointment(appointment);
    component.closeAppointment();

    expect(component.selectedAppointment()).toBeNull();
  });

  it('recharge les rendez-vous après une modification', () => {
    component.openAppointment(appointment);
    component.onAppointmentChanged();

    expect(component.selectedAppointment()).toBeNull();

    expect(storeMock.refreshAppointments).toHaveBeenCalledTimes(1);
  });

  it('affiche une confirmation après une annulation', () => {
    component.openAppointment(appointment);
    component.onAppointmentCancelled();

    expect(component.selectedAppointment()).toBeNull();
    expect(component.cancellationSuccess()).toBe(true);

    expect(storeMock.refreshAppointments).toHaveBeenCalledTimes(1);
  });

  it('est accessible depuis la route du tableau de bord', async () => {
    const accountRoute = routes.find((route) => route.path === 'account');

    const dashboardRoute = accountRoute?.children?.find((route) => route.path === 'dashboard');

    expect(await dashboardRoute?.loadComponent?.()).toBe(AccountDashboardComponent);
  });

  it('définit le tableau de bord comme page personnelle par défaut', () => {
    const accountRoute = routes.find((route) => route.path === 'account');

    const defaultRoute = accountRoute?.children?.find((route) => route.path === '');

    expect(defaultRoute?.redirectTo).toBe('dashboard');
  });
});

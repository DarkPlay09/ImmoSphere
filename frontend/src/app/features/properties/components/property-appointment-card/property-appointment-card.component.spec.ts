import { HttpErrorResponse } from '@angular/common/http';
import { computed, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';

import { provideTranslateService, TranslateService } from '@ngx-translate/core';

import { of, Subject, throwError } from 'rxjs';

import { beforeEach, describe, expect, it, vi } from 'vitest';

import {
  AuthSessionService,
  AuthSessionStatus,
} from '../../../auth/data-access/auth-session.service';

import { PropertyAppointmentApiService } from '../../data-access/property-appointment-api.service';

import {
  CreneauVisiteResponseDto,
  CreationRendezVousResponseDto,
} from '../../data-access/property-appointment.model';

import { PropertyAppointmentCardComponent } from './property-appointment-card.component';

describe('PropertyAppointmentCardComponent', () => {
  let fixture: ComponentFixture<PropertyAppointmentCardComponent>;

  let component: PropertyAppointmentCardComponent;

  // ==========================================
  // DONNÉES DE TEST
  // ==========================================

  const slots: CreneauVisiteResponseDto[] = [
    {
      id: 13,
      date: '2026-12-02',
      heure: '16:00:00',
      dureeMinutes: 60,
    },
    {
      id: 12,
      date: '2026-12-01',
      heure: '14:30:00',
      dureeMinutes: 45,
    },
    {
      id: 11,
      date: '2026-12-01',
      heure: '09:00:00',
      dureeMinutes: 30,
    },
  ];

  // ==========================================
  // SERVICES SIMULÉS
  // ==========================================

  const sessionStatus = signal<AuthSessionStatus>('authenticated');

  const sessionMock = {
    status: sessionStatus,

    isAuthenticated: computed(() => sessionStatus() === 'authenticated'),

    refresh: vi.fn(),
  };

  const apiMock = {
    getDisponibilites: vi.fn(),
    createAppointment: vi.fn(),
  };

  const routerMock = {
    navigate: vi.fn(),
  };

  // ==========================================
  // INITIALISATION
  // ==========================================

  beforeEach(async () => {
    vi.resetAllMocks();

    sessionStatus.set('authenticated');

    apiMock.getDisponibilites.mockReturnValue(of([...slots]));

    apiMock.createAppointment.mockReturnValue(
      of({
        id: 42,
        statut: 'Proposé',
      }),
    );

    routerMock.navigate.mockResolvedValue(true);

    await TestBed.configureTestingModule({
      imports: [PropertyAppointmentCardComponent],

      providers: [
        provideTranslateService({
          lang: 'fr',
          fallbackLang: 'fr',
        }),

        {
          provide: AuthSessionService,
          useValue: sessionMock,
        },

        {
          provide: PropertyAppointmentApiService,
          useValue: apiMock,
        },

        {
          provide: Router,
          useValue: routerMock,
        },
      ],
    }).compileComponents();

    const translate = TestBed.inject(TranslateService);

    translate.setTranslation('fr', {
      propertyDetail: {
        appointment: {
          locale: 'fr-BE',
        },
      },
    });
  });

  // ==========================================
  // MÉTHODES UTILITAIRES
  // ==========================================

  function createComponent(): void {
    fixture = TestBed.createComponent(PropertyAppointmentCardComponent);

    component = fixture.componentInstance;

    fixture.componentRef.setInput('propertyId', 15);

    fixture.detectChanges();
  }

  function getBookingButton(): HTMLButtonElement {
    return fixture.nativeElement.querySelector('.appointment-card__action');
  }

  function selectFirstSlot(): void {
    component.selectDate('2026-12-01');
    component.selectSlot(11);

    fixture.detectChanges();
  }

  // ==========================================
  // CHARGEMENT DES DISPONIBILITÉS
  // ==========================================

  it('crée le composant', () => {
    createComponent();

    expect(component).toBeTruthy();
  });

  it('charge les disponibilités du bien demandé', () => {
    createComponent();

    expect(apiMock.getDisponibilites).toHaveBeenCalledWith(15);

    expect(component.state()).toBe('success');

    expect(component.slots()).toEqual(slots);
  });

  it('affiche un état de chargement', () => {
    const request = new Subject<CreneauVisiteResponseDto[]>();

    apiMock.getDisponibilites.mockReturnValue(request);

    createComponent();

    expect(component.state()).toBe('loading');

    expect(fixture.nativeElement.querySelector('.appointment-card__loader')).not.toBeNull();

    request.next(slots);
    request.complete();

    fixture.detectChanges();

    expect(component.state()).toBe('success');
  });

  it('gère une liste de disponibilités vide', () => {
    apiMock.getDisponibilites.mockReturnValue(of([]));

    createComponent();

    expect(component.state()).toBe('success');

    expect(component.availableDates()).toEqual([]);

    expect(component.selectedDate()).toBeNull();

    expect(fixture.nativeElement.querySelector('.appointment-card__dates')).toBeNull();
  });

  it('permet de réessayer après une erreur de chargement', () => {
    apiMock.getDisponibilites
      .mockReturnValueOnce(
        throwError(
          () =>
            new HttpErrorResponse({
              status: 500,
            }),
        ),
      )
      .mockReturnValueOnce(of(slots));

    createComponent();

    expect(component.state()).toBe('error');

    const retryButton: HTMLButtonElement = fixture.nativeElement.querySelector(
      '.appointment-card__retry',
    );

    retryButton.click();

    fixture.detectChanges();

    expect(component.state()).toBe('success');

    expect(apiMock.getDisponibilites).toHaveBeenCalledTimes(2);
  });

  // ==========================================
  // SÉLECTION DES DATES ET HORAIRES
  // ==========================================

  it('trie les dates et supprime les doublons', () => {
    createComponent();

    expect(component.availableDates()).toEqual(['2026-12-01', '2026-12-02']);
  });

  it('sélectionne automatiquement la première date', () => {
    createComponent();

    expect(component.selectedDate()).toBe('2026-12-01');
  });

  it('affiche les horaires de la date sélectionnée dans le bon ordre', () => {
    createComponent();

    expect(component.availableSlots().map((slot) => slot.id)).toEqual([11, 12]);
  });

  it('réinitialise le créneau lors du changement de date', () => {
    createComponent();

    selectFirstSlot();

    component.selectDate('2026-12-02');

    fixture.detectChanges();

    expect(component.selectedSlot()).toBeNull();

    expect(component.availableSlots().map((slot) => slot.id)).toEqual([13]);
  });

  it('refuse un créneau qui ne correspond pas à la date sélectionnée', () => {
    createComponent();

    component.selectSlot(13);

    expect(component.selectedSlot()).toBeNull();
  });

  it('récupère la durée réelle du créneau sélectionné', () => {
    createComponent();

    component.selectSlot(12);

    fixture.detectChanges();

    expect(component.selectedSlot()?.dureeMinutes).toBe(45);
  });

  it('recharge les disponibilités lorsque le bien change', () => {
    createComponent();

    selectFirstSlot();

    fixture.componentRef.setInput('propertyId', 20);

    fixture.detectChanges();

    expect(apiMock.getDisponibilites).toHaveBeenLastCalledWith(20);

    expect(component.selectedSlot()).toBeNull();
  });

  // ==========================================
  // AUTHENTIFICATION
  // ==========================================

  it('redirige un utilisateur non connecté vers la connexion', () => {
    sessionStatus.set('anonymous');

    createComponent();

    getBookingButton().click();

    expect(routerMock.navigate).toHaveBeenCalledWith(['/login']);

    expect(apiMock.createAppointment).not.toHaveBeenCalled();
  });

  it('désactive le bouton pendant la vérification de session', () => {
    sessionStatus.set('loading');

    createComponent();

    selectFirstSlot();

    expect(getBookingButton().disabled).toBe(true);
  });

  it('permet de relancer la vérification de session', () => {
    sessionStatus.set('error');

    createComponent();

    getBookingButton().click();

    expect(sessionMock.refresh).toHaveBeenCalledTimes(1);

    expect(apiMock.createAppointment).not.toHaveBeenCalled();
  });

  // ==========================================
  // RÉSERVATION
  // ==========================================

  it('empêche la réservation sans créneau sélectionné', () => {
    createComponent();

    expect(getBookingButton().disabled).toBe(true);

    component.bookAppointment();

    expect(apiMock.createAppointment).not.toHaveBeenCalled();
  });

  it('envoie les bons identifiants au backend', () => {
    createComponent();

    selectFirstSlot();

    expect(getBookingButton().disabled).toBe(false);

    getBookingButton().click();

    expect(apiMock.createAppointment).toHaveBeenCalledWith({
      bienId: 15,
      disponibiliteId: 11,
    });
  });

  it('empêche les réservations multiples pendant un envoi', () => {
    const request = new Subject<CreationRendezVousResponseDto>();

    apiMock.createAppointment.mockReturnValue(request);

    createComponent();

    selectFirstSlot();

    component.bookAppointment();

    fixture.detectChanges();

    expect(component.isSubmitting()).toBe(true);

    expect(getBookingButton().disabled).toBe(true);

    component.bookAppointment();

    expect(apiMock.createAppointment).toHaveBeenCalledTimes(1);

    request.next({
      id: 42,
      statut: 'Proposé',
    });

    request.complete();

    fixture.detectChanges();

    expect(component.isSubmitting()).toBe(false);
  });

  it('affiche une confirmation et actualise les créneaux après réservation', () => {
    apiMock.getDisponibilites
      .mockReturnValueOnce(of(slots))
      .mockReturnValueOnce(of(slots.filter((slot) => slot.id !== 11)));

    createComponent();

    selectFirstSlot();

    component.bookAppointment();

    fixture.detectChanges();

    expect(component.feedback()?.type).toBe('success');

    expect(component.feedback()?.translationKey).toBe('propertyDetail.appointment.bookingSuccess');

    expect(component.selectedSlot()).toBeNull();

    expect(component.slots().some((slot) => slot.id === 11)).toBe(false);

    expect(apiMock.getDisponibilites).toHaveBeenCalledTimes(2);

    expect(
      fixture.nativeElement.querySelector('.appointment-card__notification.is-success'),
    ).not.toBeNull();
  });

  // ==========================================
  // ERREURS MÉTIER
  // ==========================================

  it('gère un créneau déjà réservé par un autre utilisateur', () => {
    apiMock.createAppointment.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 409,

            error: {
              code: 'slot_unavailable',
            },
          }),
      ),
    );

    apiMock.getDisponibilites
      .mockReturnValueOnce(of(slots))
      .mockReturnValueOnce(of(slots.filter((slot) => slot.id !== 11)));

    createComponent();

    selectFirstSlot();

    component.bookAppointment();

    fixture.detectChanges();

    expect(component.feedback()?.type).toBe('error');

    expect(component.feedback()?.translationKey).toBe(
      'propertyDetail.appointment.errors.slotUnavailable',
    );

    expect(component.selectedSlot()).toBeNull();

    expect(component.slots().some((slot) => slot.id === 11)).toBe(false);

    expect(apiMock.getDisponibilites).toHaveBeenCalledTimes(2);
  });

  it('affiche une erreur si un propriétaire réserve son propre bien', () => {
    apiMock.createAppointment.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 403,

            error: {
              code: 'own_property',
            },
          }),
      ),
    );

    createComponent();

    selectFirstSlot();

    component.bookAppointment();

    fixture.detectChanges();

    expect(component.feedback()?.translationKey).toBe(
      'propertyDetail.appointment.errors.ownProperty',
    );

    expect(component.isSubmitting()).toBe(false);

    expect(fixture.nativeElement.querySelector('[role="alert"]')).not.toBeNull();
  });

  it('actualise la session après une erreur HTTP 401', () => {
    apiMock.createAppointment.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 401,
          }),
      ),
    );

    createComponent();

    selectFirstSlot();

    component.bookAppointment();

    expect(sessionMock.refresh).toHaveBeenCalledTimes(1);

    expect(component.feedback()?.translationKey).toBe(
      'propertyDetail.appointment.errors.sessionExpired',
    );
  });

  it('ne renvoie pas automatiquement une réservation après une erreur réseau', () => {
    apiMock.createAppointment.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 0,
          }),
      ),
    );

    createComponent();

    selectFirstSlot();

    component.bookAppointment();

    fixture.detectChanges();

    expect(apiMock.createAppointment).toHaveBeenCalledTimes(1);

    expect(component.feedback()?.translationKey).toBe(
      'propertyDetail.appointment.errors.uncertain',
    );

    expect(component.isSubmitting()).toBe(false);

    expect(apiMock.getDisponibilites).toHaveBeenCalledTimes(2);
  });
});

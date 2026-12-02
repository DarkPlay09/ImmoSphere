import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  effect,
  inject,
  input,
  signal,
} from '@angular/core';

import { TranslatePipe } from '@ngx-translate/core';

import { PropertyAppointmentApiService } from '../../data-access/property-appointment-api.service';

import { CreneauVisiteResponseDto } from '../../data-access/property-appointment.model';

import { HttpErrorResponse } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';

import { AuthSessionService } from '../../../auth/data-access/auth-session.service';

type AvailabilityState = 'loading' | 'success' | 'error';

interface BookingFeedback {
  propertyId: number;
  type: 'success' | 'error';
  translationKey: string;
}

@Component({
  selector: 'app-property-appointment-card',
  imports: [TranslatePipe],
  templateUrl: './property-appointment-card.component.html',
  styleUrl: './property-appointment-card.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PropertyAppointmentCardComponent {
  private readonly appointmentApi = inject(PropertyAppointmentApiService);

  private readonly session = inject(AuthSessionService);

  private readonly router = inject(Router);

  private readonly destroyRef = inject(DestroyRef);

  // ==========================================
  // IDENTIFIANT DU BIEN
  // ==========================================

  readonly propertyId = input.required<number>();

  // ==========================================
  // ÉTAT DU COMPOSANT
  // ==========================================

  readonly state = signal<AvailabilityState>('loading');

  readonly slots = signal<CreneauVisiteResponseDto[]>([]);

  readonly selectedDate = signal<string | null>(null);

  readonly selectedSlotId = signal<number | null>(null);

  private readonly reloadTrigger = signal(0);

  // ==========================================
  // ÉTAT DE LA RÉSERVATION
  // ==========================================

  readonly isSubmitting = signal(false);

  private readonly feedbackState = signal<BookingFeedback | null>(null);

  readonly feedback = computed(() => {
    const feedback = this.feedbackState();

    return feedback?.propertyId === this.propertyId() ? feedback : null;
  });

  readonly sessionStatus = this.session.status;

  readonly isAuthenticated = this.session.isAuthenticated;

  // ==========================================
  // ÉTAT DU BOUTON
  // ==========================================

  readonly isBookingDisabled = computed(() => {
    const status = this.sessionStatus();

    if (
      this.isSubmitting() ||
      this.state() !== 'success' ||
      status === 'idle' ||
      status === 'loading'
    ) {
      return true;
    }

    if (status === 'anonymous' || status === 'error') {
      return false;
    }

    return this.selectedSlot() === null;
  });

  // ==========================================
  // LIBELLÉ DU BOUTON
  // ==========================================

  readonly bookingButtonLabel = computed(() => {
    if (this.isSubmitting()) {
      return 'propertyDetail.appointment.submitting';
    }

    const status = this.sessionStatus();

    if (status === 'idle' || status === 'loading') {
      return 'propertyDetail.appointment.checkingSession';
    }

    if (status === 'error') {
      return 'propertyDetail.appointment.retrySession';
    }

    if (!this.isAuthenticated()) {
      return 'propertyDetail.appointment.loginRequired';
    }

    return 'propertyDetail.appointment.request';
  });

  // ==========================================
  // DATES DISPONIBLES
  // ==========================================

  readonly availableDates = computed(() => {
    const dates = this.slots().map((slot) => slot.date);

    return [...new Set(dates)].sort();
  });

  // ==========================================
  // CRÉNEAUX DE LA DATE SÉLECTIONNÉE
  // ==========================================

  readonly availableSlots = computed(() => {
    const date = this.selectedDate();

    if (!date) {
      return [];
    }

    return this.slots()
      .filter((slot) => slot.date === date)
      .sort((a, b) => a.heure.localeCompare(b.heure));
  });

  // ==========================================
  // CRÉNEAU SÉLECTIONNÉ
  // ==========================================

  readonly selectedSlot = computed(() => {
    const id = this.selectedSlotId();

    return this.availableSlots().find((slot) => slot.id === id) ?? null;
  });

  // ==========================================
  // CHARGEMENT DES DISPONIBILITÉS
  // ==========================================

  constructor() {
    if (this.session.status() === 'idle') {
      this.session.refresh();
    }
    effect((onCleanup) => {
      const propertyId = this.propertyId();

      this.reloadTrigger();

      this.state.set('loading');
      this.slots.set([]);
      this.selectedDate.set(null);
      this.selectedSlotId.set(null);

      const subscription = this.appointmentApi.getDisponibilites(propertyId).subscribe({
        next: (slots) => {
          this.slots.set(slots);

          const firstDate = slots.map((slot) => slot.date).sort()[0] ?? null;

          this.selectedDate.set(firstDate);
          this.state.set('success');
        },

        error: () => {
          this.state.set('error');
        },
      });

      onCleanup(() => subscription.unsubscribe());
    });
  }

  // ==========================================
  // SÉLECTION D'UNE DATE
  // ==========================================

  selectDate(date: string): void {
    if (this.isSubmitting() || !this.availableDates().includes(date)) {
      return;
    }

    this.selectedDate.set(date);
    this.selectedSlotId.set(null);
    this.feedbackState.set(null);
  }

  // ==========================================
  // SÉLECTION D'UN CRÉNEAU
  // ==========================================

  selectSlot(slotId: number): void {
    if (this.isSubmitting()) {
      return;
    }

    const exists = this.availableSlots().some((slot) => slot.id === slotId);

    if (!exists) {
      return;
    }

    this.selectedSlotId.set(slotId);
    this.feedbackState.set(null);
  }

  // ==========================================
  // RELANCER LE CHARGEMENT
  // ==========================================

  reload(): void {
    this.reloadTrigger.update((value) => value + 1);
  }

  // ==========================================
  // CRÉATION D'UNE DEMANDE DE RENDEZ-VOUS
  // ==========================================

  bookAppointment(): void {
    if (this.isBookingDisabled()) {
      return;
    }

    // 1. Réessayer si la vérification de session a échoué.

    if (this.sessionStatus() === 'error') {
      this.session.refresh();
      return;
    }

    // 2. Rediriger l'utilisateur non connecté.

    if (!this.isAuthenticated()) {
      void this.router.navigate(['/login']);
      return;
    }

    // 3. Vérifier le créneau sélectionné.

    const slot = this.selectedSlot();

    if (!slot) {
      return;
    }

    const propertyId = this.propertyId();

    // 4. Préparer l'envoi de la demande.

    this.isSubmitting.set(true);
    this.feedbackState.set(null);

    // 5. Envoyer la demande au backend.

    this.appointmentApi
      .createAppointment({
        bienId: propertyId,
        disponibiliteId: slot.id,
      })
      .pipe(
        takeUntilDestroyed(this.destroyRef),

        finalize(() => {
          this.isSubmitting.set(false);
        }),
      )
      .subscribe({
        next: () => {
          // Ignorer une réponse liée à un autre bien.

          if (this.propertyId() !== propertyId) {
            return;
          }

          // 6. Afficher la confirmation.

          this.feedbackState.set({
            propertyId,
            type: 'success',
            translationKey: 'propertyDetail.appointment.bookingSuccess',
          });

          // 7. Retirer immédiatement le créneau réservé.

          this.slots.update((slots) => slots.filter((item) => item.id !== slot.id));

          this.selectedSlotId.set(null);

          // 8. Actualiser les disponibilités réelles.

          this.reload();
        },

        error: (error: HttpErrorResponse) => {
          if (this.propertyId() !== propertyId) {
            return;
          }

          this.handleBookingError(error, propertyId);
        },
      });
  }

  // ==========================================
  // GESTION DES ERREURS DE RÉSERVATION
  // ==========================================

  private handleBookingError(error: HttpErrorResponse, propertyId: number): void {
    const code = error.error?.code;

    let translationKey = 'propertyDetail.appointment.errors.generic';

    // SESSION EXPIRÉE OU INVALIDE

    if (error.status === 401) {
      translationKey = 'propertyDetail.appointment.errors.sessionExpired';

      this.session.refresh();
    }

    // ERREURS MÉTIER
    else {
      switch (code) {
        case 'slot_unavailable':
        case 'slot_not_found':
          translationKey = 'propertyDetail.appointment.errors.slotUnavailable';

          this.selectedSlotId.set(null);
          this.reload();
          break;

        case 'own_property':
          translationKey = 'propertyDetail.appointment.errors.ownProperty';
          break;

        case 'advertiser_unavailable':
          translationKey = 'propertyDetail.appointment.errors.advertiserUnavailable';
          break;

        case 'property_not_found':
          translationKey = 'propertyDetail.appointment.errors.propertyNotFound';

          this.reload();
          break;

        case 'user_profile_not_found':
          translationKey = 'propertyDetail.appointment.errors.profileNotFound';
          break;

        case 'invalid_identifier':
          translationKey = 'propertyDetail.appointment.errors.invalidIdentifier';
          break;

        case 'access_denied':
          translationKey = 'propertyDetail.appointment.errors.accessDenied';
          break;

        case 'property_unavailable':
          translationKey = 'propertyCommercialStatus.visits.generic';

          this.slots.set([]);
          this.selectedDate.set(null);
          this.selectedSlotId.set(null);

          this.reload();
          break;

        default:
          if (error.status === 403) {
            translationKey = 'propertyDetail.appointment.errors.accessDenied';
          }

          if (error.status === 0 || error.status >= 500) {
            translationKey = 'propertyDetail.appointment.errors.uncertain';

            this.reload();
          }

          break;
      }
    }

    this.feedbackState.set({
      propertyId,
      type: 'error',
      translationKey,
    });
  }

  // ==========================================
  // FORMATAGE DES DATES ET HEURES
  // ==========================================

  formatDate(date: string, locale: string, part: 'weekday' | 'day' | 'month'): string {
    const value = new Date(`${date}T00:00:00Z`);

    const options: Intl.DateTimeFormatOptions = {
      timeZone: 'UTC',
    };

    switch (part) {
      case 'weekday':
        options.weekday = 'short';
        break;

      case 'day':
        options.day = 'numeric';
        break;

      case 'month':
        options.month = 'short';
        break;
    }

    return new Intl.DateTimeFormat(locale, options).format(value);
  }

  formatTime(time: string): string {
    return time.slice(0, 5);
  }
}

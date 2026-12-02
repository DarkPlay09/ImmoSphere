import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  input,
  OnInit,
  output,
  signal,
} from '@angular/core';

import { HttpErrorResponse } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { finalize } from 'rxjs';

import { environment } from '../../../../../../environments/environments';

import { DrawerComponent } from '../../../../shared/ui/drawer/drawer.component';
import { StatusBadgeComponent } from '../../../../shared/ui/status-badge/status-badge.component';
import { AvatarComponent } from '../../../../shared/ui/avatar/avatar.component';
import { ActionButtonComponent } from '../../../../shared/ui/action-button/action-button.component';
import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';

import { PropertyAppointmentApiService } from '../../../properties/data-access/property-appointment-api.service';
import { PropertyDetailApiService } from '../../../properties/data-access/property-detail-api.service';

import type { CreneauVisiteResponseDto } from '../../../properties/data-access/property-appointment.model';

import { AppointmentsApiService } from '../../data-access/appointments-api.service';

import {
  Appointment,
  getAppointmentDayKey,
  getAppointmentStatus,
} from '../../models/appointment.model';

import type { AppointmentModificationConsultation } from '../../models/appointment-modification.model';

type DrawerView = 'details' | 'reschedule' | 'cancel';
type ModificationAction = 'accepter' | 'refuser';

interface ModificationResponseChoice {
  modificationId: number;
  action: ModificationAction;
}

const MINIMUM_DELAY_MS = 24 * 60 * 60 * 1000;

const STATUS_TONES = {
  pending: 'warning',
  confirmed: 'success',
  refused: 'danger',
  cancelled: 'neutral',
  unknown: 'neutral',
} as const;

@Component({
  selector: 'app-appointment-details-drawer',
  standalone: true,
  imports: [
    RouterLink,
    TranslatePipe,
    DrawerComponent,
    StatusBadgeComponent,
    AvatarComponent,
    ActionButtonComponent,
    AlertComponent,
    LoadingStateComponent,
  ],
  templateUrl: './appointment-details-drawer.component.html',
  styleUrl: './appointment-details-drawer.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AppointmentDetailsDrawerComponent implements OnInit {
  private readonly api = inject(AppointmentsApiService);
  private readonly availabilityApi = inject(PropertyAppointmentApiService);
  private readonly propertyApi = inject(PropertyDetailApiService);
  private readonly destroyRef = inject(DestroyRef);

  readonly appointment = input.required<Appointment>();

  readonly closeRequested = output<void>();
  readonly changed = output<void>();

  readonly cancelled = output<number>();
  readonly cancellationReason = signal('');
  readonly cancellationReasonMaxLength = 500;

  readonly canCancel = computed(() => {
    const status = this.status();

    return (
      (status === 'pending' || status === 'confirmed') &&
      Date.parse(this.appointment().dateHeureUtc) > Date.now()
    );
  });

  readonly cancellationReasonValid = computed(
    () => this.cancellationReason().length <= this.cancellationReasonMaxLength,
  );

  readonly view = signal<DrawerView>('details');

  readonly price = signal<number | null>(null);
  readonly imageFailed = signal(false);

  readonly modifications = signal<AppointmentModificationConsultation[]>([]);
  readonly modificationsLoading = signal(true);
  readonly modificationsError = signal(false);

  readonly slots = signal<CreneauVisiteResponseDto[]>([]);
  readonly slotsLoading = signal(false);
  readonly slotsError = signal(false);

  readonly selectedDate = signal<string | null>(null);
  readonly selectedSlotId = signal<number | null>(null);

  readonly submitting = signal(false);
  readonly errorKey = signal<string | null>(null);
  readonly success = signal(false);

  readonly responseChoice = signal<ModificationResponseChoice | null>(null);

  readonly responseResult = signal<'Acceptee' | 'Refusee' | null>(null);

  readonly status = computed(() => getAppointmentStatus(this.appointment().statut));

  readonly statusTone = computed(() => STATUS_TONES[this.status()]);

  readonly statusLabelKey = computed(() => `appointments.status.${this.status()}`);

  readonly titleKey = computed(() => {
    switch (this.view()) {
      case 'reschedule':
        return 'appointments.reschedule.title';

      case 'cancel':
        return 'appointments.cancellation.title';

      default:
        return 'appointments.details.title';
    }
  });

  readonly imageUrl = computed(() => {
    const path = this.appointment().imagePrincipale?.trim();

    if (!path) {
      return null;
    }

    if (/^https?:\/\//i.test(path)) {
      return path;
    }

    return `${environment.apiUrl.replace(/\/+$/, '')}/${path.replace(/^\/+/, '')}`;
  });

  readonly location = computed(() => {
    const item = this.appointment();

    const locality = [item.codePostal, item.localite].filter(Boolean).join(' ');

    const street = [item.rue, item.numero].filter(Boolean).join(' ');

    return [locality, street].filter(Boolean).join(' · ');
  });

  readonly contactName = computed(() => {
    const item = this.appointment();

    const names =
      item.direction === 'sent'
        ? [item.prenomAnnonceur, item.nomAnnonceur]
        : [item.prenomDemandeur, item.nomDemandeur];

    return names
      .map((name) => name?.trim())
      .filter(Boolean)
      .join(' ');
  });

  readonly contactLabelKey = computed(() =>
    this.appointment().direction === 'sent'
      ? 'appointments.card.advertiser'
      : 'appointments.card.client',
  );

  readonly pendingModification = computed(
    () => this.modifications().find((item) => item.modification.statut === 'EnAttente') ?? null,
  );

  readonly canRespond = computed(() => {
    const pending = this.pendingModification();

    return (
      pending !== null &&
      pending.peutRepondre &&
      !pending.estInitiateur &&
      Date.parse(pending.modification.expireLeUtc) > Date.now() &&
      !this.modificationsLoading() &&
      !this.modificationsError() &&
      !this.submitting()
    );
  });

  readonly latestProcessedModification = computed(
    () =>
      this.modifications()
        .filter((item) => item.modification.statut !== 'EnAttente')
        .sort(
          (first, second) =>
            Date.parse(second.modification.creeLeUtc) - Date.parse(first.modification.creeLeUtc) ||
            second.modification.id - first.modification.id,
        )[0] ?? null,
  );

  readonly respectsDeadline = computed(
    () => Date.parse(this.appointment().dateHeureUtc) - Date.now() > MINIMUM_DELAY_MS,
  );

  readonly canReschedule = computed(
    () =>
      this.status() === 'confirmed' &&
      this.respectsDeadline() &&
      this.appointment().bienId !== null &&
      this.appointment().disponibiliteId !== null &&
      !this.modificationsLoading() &&
      !this.modificationsError() &&
      !this.pendingModification(),
  );

  readonly availableDates = computed(() =>
    [...new Set(this.slots().map((slot) => slot.date))].sort(),
  );

  readonly availableSlots = computed(() =>
    this.slots()
      .filter((slot) => slot.date === this.selectedDate())
      .sort((a, b) => a.heure.localeCompare(b.heure)),
  );

  readonly selectedSlot = computed(
    () => this.availableSlots().find((slot) => slot.id === this.selectedSlotId()) ?? null,
  );

  ngOnInit(): void {
    this.loadModifications();
    this.loadProperty();
  }

  loadModifications(): void {
    this.modificationsLoading.set(true);
    this.modificationsError.set(false);

    this.api
      .getModifications(this.appointment().id)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.modificationsLoading.set(false)),
      )
      .subscribe({
        next: (modifications) => {
          this.modifications.set(modifications);
        },
        error: () => {
          this.modificationsError.set(true);
        },
      });
  }

  private loadProperty(): void {
    const propertyId = this.appointment().bienId;

    if (propertyId === null) {
      return;
    }

    this.propertyApi
      .getById(propertyId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (property) => {
          this.price.set(property.prix);
        },
        error: () => {
          this.price.set(null);
        },
      });
  }

  openReschedule(): void {
    if (!this.canReschedule()) {
      return;
    }

    if (Date.parse(this.appointment().dateHeureUtc) - Date.now() <= MINIMUM_DELAY_MS) {
      this.errorKey.set('appointments.reschedule.errors.deadline');
      return;
    }

    this.errorKey.set(null);
    this.success.set(false);
    this.responseResult.set(null);
    this.view.set('reschedule');
    this.loadSlots();
  }

  backToDetails(): void {
    if (this.submitting()) {
      return;
    }

    this.errorKey.set(null);
    this.view.set('details');
  }

  loadSlots(): void {
    const propertyId = this.appointment().bienId;

    if (propertyId === null || this.slotsLoading()) {
      return;
    }

    this.slotsLoading.set(true);
    this.slotsError.set(false);

    this.slots.set([]);
    this.selectedDate.set(null);
    this.selectedSlotId.set(null);

    this.availabilityApi
      .getDisponibilites(propertyId)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.slotsLoading.set(false)),
      )
      .subscribe({
        next: (slots) => {
          this.slots.set(
            slots.filter(
              (slot) => slot.id !== this.appointment().disponibiliteId && this.isSlotEligible(slot),
            ),
          );

          this.selectedDate.set(this.availableDates()[0] ?? null);
        },
        error: () => {
          this.slotsError.set(true);
        },
      });
  }

  selectDate(date: string): void {
    if (this.submitting() || !this.availableDates().includes(date)) {
      return;
    }

    this.selectedDate.set(date);
    this.selectedSlotId.set(null);
    this.errorKey.set(null);
  }

  selectSlot(slotId: number): void {
    if (this.submitting() || !this.availableSlots().some((slot) => slot.id === slotId)) {
      return;
    }

    this.selectedSlotId.set(slotId);
    this.errorKey.set(null);
  }

  submitModification(): void {
    const slot = this.selectedSlot();

    if (this.submitting() || this.view() !== 'reschedule' || !this.canReschedule() || !slot) {
      return;
    }

    if (Date.parse(this.appointment().dateHeureUtc) - Date.now() <= MINIMUM_DELAY_MS) {
      this.errorKey.set('appointments.reschedule.errors.deadline');
      return;
    }

    if (!this.isSlotEligible(slot)) {
      this.errorKey.set('appointments.reschedule.errors.newSlotTooClose');
      this.loadSlots();
      return;
    }

    this.submitting.set(true);
    this.errorKey.set(null);

    this.api
      .proposeModification(this.appointment().id, slot.id)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.submitting.set(false)),
      )
      .subscribe({
        next: (modification) => {
          this.modifications.update((items) => [
            {
              modification,
              estInitiateur: true,
              peutRepondre: false,
            },
            ...items,
          ]);

          this.view.set('details');
          this.success.set(true);
          this.changed.emit();
        },
        error: (error: HttpErrorResponse) => {
          this.handleModificationError(error);
        },
      });
  }

  openCancellation(): void {
    if (this.submitting() || !this.canCancel() || this.responseChoice()) {
      return;
    }

    if (Date.parse(this.appointment().dateHeureUtc) <= Date.now()) {
      this.errorKey.set('appointments.cancellation.errors.deadline');

      return;
    }

    this.errorKey.set(null);
    this.success.set(false);
    this.responseResult.set(null);
    this.cancellationReason.set('');
    this.view.set('cancel');
  }

  updateCancellationReason(value: string): void {
    if (this.submitting()) {
      return;
    }

    this.cancellationReason.set(value);
  }

  submitCancellation(): void {
    if (this.submitting() || this.view() !== 'cancel' || !this.cancellationReasonValid()) {
      return;
    }

    if (!this.canCancel() || Date.parse(this.appointment().dateHeureUtc) <= Date.now()) {
      this.errorKey.set('appointments.cancellation.errors.deadline');

      return;
    }

    const appointmentId = this.appointment().id;

    const motif = this.cancellationReason().trim() || null;

    this.submitting.set(true);
    this.errorKey.set(null);

    this.api
      .cancelAppointment(appointmentId, motif)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.submitting.set(false)),
      )
      .subscribe({
        next: () => {
          this.cancelled.emit(appointmentId);
        },
        error: (error: HttpErrorResponse) => {
          this.handleCancellationError(error);
        },
      });
  }

  private handleModificationError(error: HttpErrorResponse): void {
    const code = error.error?.code;

    switch (code) {
      case 'modification_already_pending':
        this.view.set('details');
        this.loadModifications();
        this.errorKey.set('appointments.reschedule.errors.pending');
        break;

      case 'modification_deadline_exceeded':
      case 'appointment_not_confirmed':
      case 'invalid_appointment_state':
        this.view.set('details');
        this.errorKey.set('appointments.reschedule.errors.deadline');
        break;

      case 'new_slot_too_close':
        this.errorKey.set('appointments.reschedule.errors.newSlotTooClose');
        this.loadSlots();
        break;

      case 'slot_unavailable':
      case 'slot_not_found':
      case 'same_slot':
        this.errorKey.set('propertyDetail.appointment.errors.slotUnavailable');
        this.loadSlots();
        break;

      default:
        if (error.status === 401) {
          this.errorKey.set('propertyDetail.appointment.errors.sessionExpired');
        } else if (error.status === 403) {
          this.errorKey.set('propertyDetail.appointment.errors.accessDenied');
        } else if (error.status === 0 || error.status >= 500) {
          this.view.set('details');
          this.loadModifications();
          this.errorKey.set('propertyDetail.appointment.errors.uncertain');
        } else {
          this.errorKey.set('appointments.reschedule.errors.generic');
        }
    }
  }

  private isSlotEligible(slot: CreneauVisiteResponseDto): boolean {
    const cutoff = new Date(Date.now() + MINIMUM_DELAY_MS);

    const date = getAppointmentDayKey(cutoff);

    const time = new Intl.DateTimeFormat('en-GB', {
      hour: '2-digit',
      minute: '2-digit',
      second: '2-digit',
      hourCycle: 'h23',
      timeZone: 'Europe/Brussels',
    }).format(cutoff);

    return `${slot.date}T${slot.heure.slice(0, 8)}` > `${date}T${time}`;
  }

  formatDateTime(value: string, locale: string): string {
    return new Intl.DateTimeFormat(locale, {
      weekday: 'long',
      day: 'numeric',
      month: 'long',
      year: 'numeric',
      hour: '2-digit',
      minute: '2-digit',
      hourCycle: 'h23',
      timeZone: 'Europe/Brussels',
    }).format(new Date(value));
  }

  formatDate(date: string, locale: string): string {
    return new Intl.DateTimeFormat(locale, {
      weekday: 'short',
      day: 'numeric',
      month: 'short',
      timeZone: 'UTC',
    }).format(new Date(`${date}T00:00:00Z`));
  }

  formatPrice(price: number, locale: string): string {
    return new Intl.NumberFormat(locale, {
      style: 'currency',
      currency: 'EUR',
      maximumFractionDigits: 0,
    }).format(price);
  }

  close(): void {
    if (!this.submitting()) {
      this.closeRequested.emit();
    }
  }

  chooseResponse(action: ModificationAction): void {
    const pending = this.pendingModification();

    if (!pending || !this.canRespond()) {
      return;
    }

    if (!(Date.parse(pending.modification.expireLeUtc) > Date.now())) {
      this.refreshModificationState();
      this.errorKey.set('appointments.response.errorExpired');
      return;
    }

    this.errorKey.set(null);
    this.success.set(false);
    this.responseResult.set(null);

    this.responseChoice.set({
      modificationId: pending.modification.id,
      action,
    });
  }

  cancelResponse(): void {
    if (this.submitting()) {
      return;
    }

    this.responseChoice.set(null);
    this.errorKey.set(null);
  }

  refreshModificationState(): void {
    if (this.submitting() || this.modificationsLoading()) {
      return;
    }

    this.responseChoice.set(null);
    this.loadModifications();
    this.changed.emit();
  }

  submitResponse(): void {
    const choice = this.responseChoice();
    const pending = this.pendingModification();

    if (
      !choice ||
      !pending ||
      this.submitting() ||
      this.modificationsLoading() ||
      this.modificationsError()
    ) {
      return;
    }

    if (
      pending.modification.id !== choice.modificationId ||
      !pending.peutRepondre ||
      pending.estInitiateur ||
      !(Date.parse(pending.modification.expireLeUtc) > Date.now())
    ) {
      this.refreshModificationState();
      this.errorKey.set('appointments.response.errorConflict');
      return;
    }

    this.submitting.set(true);
    this.errorKey.set(null);
    this.success.set(false);
    this.responseResult.set(null);

    const appointmentId = this.appointment().id;

    const request =
      choice.action === 'accepter'
        ? this.api.acceptModification(appointmentId, choice.modificationId)
        : this.api.refuseModification(appointmentId, choice.modificationId);

    request
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.submitting.set(false)),
      )
      .subscribe({
        next: () => {
          this.responseChoice.set(null);

          this.responseResult.set(choice.action === 'accepter' ? 'Acceptee' : 'Refusee');

          this.loadModifications();
          this.changed.emit();
        },
        error: (error: HttpErrorResponse) => {
          this.responseChoice.set(null);
          this.handleResponseError(error);
        },
      });
  }

  private handleResponseError(error: HttpErrorResponse): void {
    const code = error.error?.code;

    switch (code) {
      case 'modification_expired':
        this.errorKey.set('appointments.response.errorExpired');
        break;

      case 'modification_already_processed':
      case 'invalid_appointment_state':
      case 'slot_unavailable':
      case 'modification_not_found':
        this.errorKey.set('appointments.response.errorConflict');
        break;

      case 'access_denied':
        this.errorKey.set('appointments.response.errorAccess');
        break;

      default:
        if (error.status === 401) {
          this.errorKey.set('propertyDetail.appointment.errors.sessionExpired');
        } else if (error.status === 403) {
          this.errorKey.set('appointments.response.errorAccess');
        } else if (error.status === 0 || error.status >= 500) {
          this.errorKey.set('appointments.response.errorUncertain');
        } else {
          this.errorKey.set('appointments.response.errorGeneric');
        }
    }

    if (error.status === 404 || error.status === 409 || error.status === 0 || error.status >= 500) {
      this.loadModifications();
      this.changed.emit();
    }
  }

  private handleCancellationError(error: HttpErrorResponse): void {
    const code = error.error?.code;

    switch (code) {
      case 'cancellation_deadline_exceeded':
        this.errorKey.set('appointments.cancellation.errors.deadline');
        break;

      case 'invalid_appointment_state':
      case 'appointment_not_found':
        this.errorKey.set('appointments.cancellation.errors.conflict');
        break;

      case 'slot_unavailable':
        this.errorKey.set('appointments.cancellation.errors.slotUnavailable');
        break;

      case 'invalid_cancellation_reason':
        this.errorKey.set('appointments.cancellation.errors.reason');
        break;

      case 'access_denied':
        this.errorKey.set('propertyDetail.appointment.errors.accessDenied');
        break;

      default:
        if (error.status === 401) {
          this.errorKey.set('propertyDetail.appointment.errors.sessionExpired');
        } else if (error.status === 403) {
          this.errorKey.set('propertyDetail.appointment.errors.accessDenied');
        } else if (error.status === 0 || error.status >= 500) {
          this.errorKey.set('appointments.cancellation.errors.uncertain');
        } else {
          this.errorKey.set('appointments.cancellation.errors.generic');
        }
    }

    if (error.status === 404 || error.status === 409 || error.status === 0 || error.status >= 500) {
      this.view.set('details');
      this.loadModifications();
      this.changed.emit();
    }
  }
}

import { HttpErrorResponse } from '@angular/common/http';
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
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { finalize } from 'rxjs';

import { DrawerComponent } from '../../../../shared/ui/drawer/drawer.component';
import { ActionButtonComponent } from '../../../../shared/ui/action-button/action-button.component';
import { AvatarComponent } from '../../../../shared/ui/avatar/avatar.component';
import { AlertComponent } from '../../../../shared/ui/alert/alert.component';

import { PropertyAvailabilityApiService } from '../../data-access/property-availability-api.service';

import {
  addCalendarDays,
  formatSlotTime,
  getTodayKey,
  parseCalendarDate,
  timeToMinutes,
} from '../../data-access/property-availability.model';

import type {
  AvailabilitySlot,
  CreateAvailabilityRequest,
  PropertyAvailability,
} from '../../data-access/property-availability.model';

@Component({
  selector: 'app-availability-slot-drawer',
  standalone: true,
  imports: [TranslatePipe, DrawerComponent, ActionButtonComponent, AvatarComponent, AlertComponent],
  templateUrl: './availability-slot-drawer.component.html',
  styleUrl: './availability-slot-drawer.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AvailabilitySlotDrawerComponent implements OnInit {
  private readonly api = inject(PropertyAvailabilityApiService);

  private readonly destroyRef = inject(DestroyRef);

  private readonly translate = inject(TranslateService);

  readonly property = input.required<PropertyAvailability>();

  readonly imageUrl = input<string | null>(null);

  readonly initialDate = input<string | null>(null);

  readonly slotToEdit = input<AvailabilitySlot | null>(null);

  readonly closeRequested = output<void>();

  readonly created = output<AvailabilitySlot>();

  readonly updated = output<AvailabilitySlot>();

  readonly refreshRequested = output<void>();

  readonly date = signal('');

  readonly startTime = signal('14:30');

  readonly endTime = signal('15:00');

  readonly submitting = signal(false);

  readonly imageFailed = signal(false);

  readonly errorKey = signal<string | null>(null);

  readonly refreshRequired = signal(false);

  readonly minDate = getTodayKey();

  readonly minDuration = 15;

  readonly maxDuration = 120;

  readonly recommendedDuration = 30;

  readonly formatTime = formatSlotTime;

  readonly isEditing = computed(() => this.slotToEdit() !== null);

  readonly titleKey = computed(() =>
    this.isEditing() ? 'propertyAvailability.form.editTitle' : 'propertyAvailability.form.title',
  );

  readonly submitKey = computed(() =>
    this.isEditing() ? 'propertyAvailability.form.editSubmit' : 'propertyAvailability.form.submit',
  );

  readonly submittingKey = computed(() =>
    this.isEditing()
      ? 'propertyAvailability.form.editSubmitting'
      : 'propertyAvailability.form.submitting',
  );

  readonly originalDateLabel = computed(() => {
    const slot = this.slotToEdit();

    if (!slot) {
      return '';
    }

    return new Intl.DateTimeFormat(this.translate.currentLang() ?? 'fr-BE', {
      dateStyle: 'full',
      timeZone: 'UTC',
    }).format(parseCalendarDate(slot.date));
  });

  readonly duration = computed(() => {
    const start = this.startTime();
    const end = this.endTime();

    if (!start || !end) {
      return 0;
    }

    const duration = timeToMinutes(end) - timeToMinutes(start);

    return Number.isFinite(duration) ? duration : 0;
  });

  readonly hasChanges = computed(() => {
    const slot = this.slotToEdit();

    if (!slot) {
      return true;
    }

    return (
      this.date() !== slot.date ||
      this.startTime() !== slot.heureDebut.slice(0, 5) ||
      this.endTime() !== (slot.heureFin?.slice(0, 5) ?? '')
    );
  });

  readonly address = computed(() => {
    const property = this.property();

    const street = [property.rue, property.numero].filter(Boolean).join(' ');

    const city = [property.codePostal, property.localite].filter(Boolean).join(' ');

    return [street, city].filter(Boolean).join(', ');
  });

  readonly hasOverlap = computed(() => {
    const date = this.date();
    const start = timeToMinutes(this.startTime());
    const end = timeToMinutes(this.endTime());
    const excludedSlotId = this.slotToEdit()?.id;

    if (!Number.isFinite(start) || !Number.isFinite(end) || end <= start) {
      return false;
    }

    return this.property().creneaux.some((slot) => {
      if (slot.id === excludedSlotId || slot.date !== date || slot.etat === 'Retire') {
        return false;
      }

      const existingStart = timeToMinutes(slot.heureDebut);

      const existingEnd = existingStart + slot.dureeMinutes;

      return start < existingEnd && end > existingStart;
    });
  });

  readonly validationKey = computed(() => {
    if (!this.date() || !this.startTime() || !this.endTime()) {
      return 'propertyAvailability.form.errors.required';
    }

    const timePattern = /^([01]\d|2[0-3]):[0-5]\d$/;

    if (!timePattern.test(this.startTime()) || !timePattern.test(this.endTime())) {
      return 'propertyAvailability.form.errors.localTime';
    }

    if (!this.isFutureDateTime()) {
      return 'propertyAvailability.form.errors.past';
    }

    if (this.duration() <= 0) {
      return 'propertyAvailability.form.errors.range';
    }

    if (this.duration() < this.minDuration || this.duration() > this.maxDuration) {
      return 'propertyAvailability.form.errors.duration';
    }

    if (this.hasOverlap()) {
      return 'propertyAvailability.form.errors.overlap';
    }

    return null;
  });

  readonly canSubmit = computed(() => {
    const slot = this.slotToEdit();

    return (
      this.property().peutAjouter &&
      (slot === null || (slot.peutModifier && slot.etat === 'Libre')) &&
      this.hasChanges() &&
      this.validationKey() === null &&
      !this.submitting() &&
      !this.refreshRequired()
    );
  });

  ngOnInit(): void {
    const slot = this.slotToEdit();

    if (slot) {
      this.date.set(slot.date);
      this.startTime.set(slot.heureDebut.slice(0, 5));
      this.endTime.set(slot.heureFin?.slice(0, 5) ?? '');

      return;
    }

    const initialDate = this.initialDate();
    const today = getTodayKey();

    this.date.set(initialDate && initialDate >= today ? initialDate : addCalendarDays(today, 1));
  }

  updateDate(value: string): void {
    this.date.set(value);
    this.errorKey.set(null);
  }

  updateStartTime(value: string): void {
    this.startTime.set(value);
    this.errorKey.set(null);
  }

  updateEndTime(value: string): void {
    this.endTime.set(value);
    this.errorKey.set(null);
  }

  submit(): void {
    if (!this.canSubmit()) {
      return;
    }

    if (!this.isFutureDateTime()) {
      this.errorKey.set('propertyAvailability.form.errors.past');

      return;
    }

    const propertyId = this.property().bienId;
    const slotToEdit = this.slotToEdit();

    const request: CreateAvailabilityRequest = {
      date: this.date(),
      heureDebut: `${this.startTime()}:00`,
      heureFin: `${this.endTime()}:00`,
    };

    this.submitting.set(true);
    this.errorKey.set(null);

    const request$ = slotToEdit
      ? this.api.updateSlot(propertyId, slotToEdit.id, request)
      : this.api.createSlot(propertyId, request);

    request$
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.submitting.set(false)),
      )
      .subscribe({
        next: (slot) => {
          if (slotToEdit) {
            this.updated.emit(slot);
          } else {
            this.created.emit(slot);
          }
        },
        error: (error: HttpErrorResponse) => {
          this.errorKey.set(this.resolveErrorKey(error));

          if (
            error.status === 0 ||
            error.status >= 500 ||
            error.status === 401 ||
            error.status === 403 ||
            error.status === 404 ||
            error.status === 409
          ) {
            this.refreshRequired.set(true);
          }
        },
      });
  }

  close(): void {
    if (this.submitting()) {
      return;
    }

    if (this.refreshRequired()) {
      this.refreshRequested.emit();

      return;
    }

    this.closeRequested.emit();
  }

  private isFutureDateTime(): boolean {
    const date = this.date();
    const time = this.startTime();

    if (!/^\d{4}-\d{2}-\d{2}$/.test(date) || !/^\d{2}:\d{2}$/.test(time)) {
      return false;
    }

    const parts = new Intl.DateTimeFormat('en-GB', {
      timeZone: 'Europe/Brussels',
      year: 'numeric',
      month: '2-digit',
      day: '2-digit',
      hour: '2-digit',
      minute: '2-digit',
      hourCycle: 'h23',
    }).formatToParts(new Date());

    const get = (type: string) => parts.find((part) => part.type === type)?.value ?? '';

    const now = `${get('year')}-${get('month')}-${get('day')}` + `T${get('hour')}:${get('minute')}`;

    return `${date}T${time}` > now;
  }

  private resolveErrorKey(error: HttpErrorResponse): string {
    const prefix = 'propertyAvailability.form.errors';

    switch (error.error?.code) {
      case 'slot_overlap':
        return `${prefix}.overlap`;

      case 'slot_in_past':
        return `${prefix}.past`;

      case 'invalid_time_range':
        return `${prefix}.range`;

      case 'invalid_duration':
        return `${prefix}.duration`;

      case 'invalid_time_precision':
      case 'invalid_local_time':
        return `${prefix}.localTime`;

      case 'property_unavailable':
      case 'listing_not_eligible':
        return 'propertyAvailability.errors.unavailable';

      case 'availability_state_conflict':
        return `${prefix}.conflict`;

      case 'slot_not_available':
        return `${prefix}.slotUnavailable`;

      case 'slot_not_found':
        return `${prefix}.slotNotFound`;
    }

    switch (error.status) {
      case 401:
        return 'propertyCommercialStatus.errors.sessionExpired';

      case 403:
        return 'propertyCommercialStatus.errors.accessDenied';

      case 404:
        return 'propertyAvailability.errors.notFound';

      default:
        if (error.status === 0 || error.status >= 500) {
          return this.isEditing() ? `${prefix}.editUncertain` : `${prefix}.uncertain`;
        }

        return this.isEditing() ? `${prefix}.editGeneric` : `${prefix}.generic`;
    }
  }
}

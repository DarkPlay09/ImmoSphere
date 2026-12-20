import { ChangeDetectionStrategy, Component, DestroyRef, computed, effect, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { DrawerComponent } from '../../../../shared/ui/drawer/drawer.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';
import { PropertyAvailabilityApiService } from '../../../properties/data-access/property-availability-api.service';
import {
  AvailabilitySlot,
  addCalendarDays,
  formatSlotTime,
  getTodayKey,
} from '../../../properties/data-access/property-availability.model';
import { AgencyListingsService } from '../../data-access/agency-listings.service';
import { AgencyListing } from '../../models/agency-listings.model';
import {
  AgencySlotCategory,
  DEFAULT_SLOT_DURATION_MINUTES,
  SLOT_DURATION_OPTIONS,
  buildAvailabilityWindow,
  classifyAgencySlot,
  computeSlotEndTime,
  isEligibleForAvailability,
  mapAvailabilityErrorKey,
} from './agency-availability-form';

interface SlotItemView {
  slot: AvailabilitySlot;
  category: AgencySlotCategory;
  timeRange: string;
}

/**
 * Tiroir de gestion des disponibilités depuis l'espace agence (KAN-455, maquette 336:2587).
 * Réutilise PropertyAvailabilityApiService (même API que le compte particulier) :
 * l'agent ou le gestionnaire ajoute ses créneaux (date, heure de début, durée) sur ses propres annonces,
 * consulte ses créneaux libres, pris et passés, et supprime un créneau libre.
 */
@Component({
  selector: 'app-agency-availability-drawer',
  standalone: true,
  imports: [RouterLink, TranslatePipe, AlertComponent, DrawerComponent, LoadingStateComponent],
  templateUrl: './agency-availability-drawer.component.html',
  styleUrl: './agency-availability-drawer.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyAvailabilityDrawerComponent {
  private readonly availabilityApi = inject(PropertyAvailabilityApiService);
  private readonly listingsApi = inject(AgencyListingsService);
  private readonly destroyRef = inject(DestroyRef);

  readonly open = input(false);
  readonly closed = output<void>();
  readonly slotChanged = output<void>();

  readonly durationOptions = SLOT_DURATION_OPTIONS;
  readonly todayKey = getTodayKey();

  readonly listingsLoading = signal(false);
  readonly ownListings = signal<AgencyListing[]>([]);
  readonly selectedPropertyId = signal<number | null>(null);

  readonly date = signal(addCalendarDays(this.todayKey, 1));
  readonly startTime = signal('10:00');
  readonly durationMinutes = signal<number>(DEFAULT_SLOT_DURATION_MINUTES);

  readonly slotsLoading = signal(false);
  readonly slots = signal<AvailabilitySlot[]>([]);
  readonly submitting = signal(false);
  readonly deletingId = signal<number | null>(null);
  readonly errorKey = signal<string | null>(null);
  readonly successKey = signal<string | null>(null);

  readonly computedEndTime = computed(() => computeSlotEndTime(this.startTime(), this.durationMinutes()));
  readonly canSubmit = computed(
    () =>
      !this.submitting() &&
      this.selectedPropertyId() !== null &&
      this.date().length > 0 &&
      this.computedEndTime() !== null,
  );

  readonly visibleSlots = computed<SlotItemView[]>(() =>
    this.slots()
      .filter((slot) => slot.etat !== 'Retire')
      .map((slot) => ({
        slot,
        category: classifyAgencySlot(slot),
        timeRange: `${formatSlotTime(slot.heureDebut)} – ${formatSlotTime(slot.heureFin)}`,
      }))
      .sort((a, b) => `${b.slot.date}T${b.slot.heureDebut}`.localeCompare(`${a.slot.date}T${a.slot.heureDebut}`)),
  );

  constructor() {
    effect(() => {
      if (this.open()) {
        this.errorKey.set(null);
        this.successKey.set(null);
        this.loadOwnListings();
      }
    });
  }

  onPropertyChange(event: Event): void {
    const id = Number((event.target as HTMLSelectElement).value);
    this.selectedPropertyId.set(Number.isInteger(id) && id > 0 ? id : null);
    this.errorKey.set(null);
    this.successKey.set(null);
    this.loadSlots();
  }

  onDateChange(event: Event): void {
    this.date.set((event.target as HTMLInputElement).value);
    this.errorKey.set(null);
  }

  onStartTimeChange(event: Event): void {
    this.startTime.set((event.target as HTMLInputElement).value);
    this.errorKey.set(null);
  }

  onDurationChange(event: Event): void {
    const value = Number((event.target as HTMLSelectElement).value);
    if (Number.isInteger(value)) {
      this.durationMinutes.set(value);
      this.errorKey.set(null);
    }
  }

  onSubmit(event: Event): void {
    event.preventDefault();
    const propertyId = this.selectedPropertyId();
    const endTime = this.computedEndTime();
    if (!propertyId || !endTime || this.submitting()) {
      return;
    }

    this.submitting.set(true);
    this.errorKey.set(null);
    this.successKey.set(null);

    this.availabilityApi
      .createSlot(propertyId, {
        date: this.date(),
        heureDebut: this.startTime(),
        heureFin: endTime,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.submitting.set(false);
          this.successKey.set('agencyManagement.appointments.availability.created');
          this.loadSlots();
          this.slotChanged.emit();
        },
        error: (error: unknown) => {
          this.submitting.set(false);
          this.errorKey.set(mapAvailabilityErrorKey(error));
        },
      });
  }

  deleteSlot(slot: AvailabilitySlot): void {
    const propertyId = this.selectedPropertyId();
    if (!propertyId || !slot.peutSupprimer || this.deletingId() !== null) {
      return;
    }

    this.deletingId.set(slot.id);
    this.errorKey.set(null);
    this.successKey.set(null);

    this.availabilityApi
      .deleteSlot(propertyId, slot.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.deletingId.set(null);
          this.successKey.set('agencyManagement.appointments.availability.deleted');
          this.loadSlots();
          this.slotChanged.emit();
        },
        error: (error: unknown) => {
          this.deletingId.set(null);
          this.errorKey.set(mapAvailabilityErrorKey(error));
        },
      });
  }

  onClose(): void {
    if (!this.submitting() && this.deletingId() === null) {
      this.closed.emit();
    }
  }

  private loadOwnListings(): void {
    this.listingsLoading.set(true);

    this.listingsApi
      .getOwnListings()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (page) => {
          const eligible = page.items.filter(isEligibleForAvailability);
          this.ownListings.set(eligible);
          this.listingsLoading.set(false);
          const currentId = this.selectedPropertyId();
          const nextId = eligible.some((item) => item.id === currentId) ? currentId : (eligible[0]?.id ?? null);
          this.selectedPropertyId.set(nextId);
          this.loadSlots();
        },
        error: () => {
          this.listingsLoading.set(false);
          this.ownListings.set([]);
          this.errorKey.set('agencyManagement.appointments.availability.errors.loadListings');
        },
      });
  }

  private loadSlots(): void {
    const propertyId = this.selectedPropertyId();
    if (!propertyId) {
      this.slots.set([]);
      return;
    }

    const { dateDebut, dateFin } = buildAvailabilityWindow();
    this.slotsLoading.set(true);

    this.availabilityApi
      .getCalendar(propertyId, dateDebut, dateFin)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (calendar) => {
          this.slots.set(calendar.creneaux);
          this.slotsLoading.set(false);
        },
        error: (error: unknown) => {
          this.slotsLoading.set(false);
          this.slots.set([]);
          this.errorKey.set(mapAvailabilityErrorKey(error));
        },
      });
  }
}

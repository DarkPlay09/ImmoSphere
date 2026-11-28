import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  signal,
} from '@angular/core';

import { TranslatePipe } from '@ngx-translate/core';

import { PropertyAppointmentApiService } from '../../data-access/property-appointment-api.service';

import { CreneauVisiteResponseDto } from '../../data-access/property-appointment.model';

type AvailabilityState = 'loading' | 'success' | 'error';

@Component({
  selector: 'app-property-appointment-card',
  imports: [TranslatePipe],
  templateUrl: './property-appointment-card.component.html',
  styleUrl: './property-appointment-card.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PropertyAppointmentCardComponent {
  private readonly appointmentApi = inject(PropertyAppointmentApiService);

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
    if (!this.availableDates().includes(date)) {
      return;
    }

    this.selectedDate.set(date);
    this.selectedSlotId.set(null);
  }

  // ==========================================
  // SÉLECTION D'UN CRÉNEAU
  // ==========================================

  selectSlot(slotId: number): void {
    const exists = this.availableSlots().some((slot) => slot.id === slotId);

    if (!exists) {
      return;
    }

    this.selectedSlotId.set(slotId);
  }

  // ==========================================
  // RELANCER LE CHARGEMENT
  // ==========================================

  reload(): void {
    this.reloadTrigger.update((value) => value + 1);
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

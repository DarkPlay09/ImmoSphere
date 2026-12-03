import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

import {
  addCalendarDays,
  formatSlotTime,
  getAvailabilityStatusKey,
  getCalendarRange,
  getTodayKey,
  parseCalendarDate,
  timeToMinutes,
} from '../../data-access/property-availability.model';

import type {
  AvailabilityCalendarView,
  AvailabilitySlot,
} from '../../data-access/property-availability.model';

interface CalendarDay {
  key: string;
  number: number;
  label: string;
  currentMonth: boolean;
  today: boolean;
  slots: AvailabilitySlot[];
}

@Component({
  selector: 'app-availability-calendar',
  standalone: true,
  imports: [TranslatePipe],
  templateUrl: './availability-calendar.component.html',
  styleUrl: './availability-calendar.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AvailabilityCalendarComponent {
  readonly slots = input.required<readonly AvailabilitySlot[]>();

  readonly anchor = input.required<string>();

  readonly view = input<AvailabilityCalendarView>('week');

  readonly locale = input('fr-BE');

  readonly selectedSlotId = input<number | null>(null);

  readonly slotSelected = output<number>();

  readonly daySelected = output<string>();

  readonly getStatusKey = getAvailabilityStatusKey;

  readonly formatTime = formatSlotTime;

  readonly hourHeight = 64;

  readonly days = computed<CalendarDay[]>(() => {
    const range = getCalendarRange(this.anchor(), this.view());

    const count = this.view() === 'week' ? 7 : 42;

    const formatter = new Intl.DateTimeFormat(this.locale(), {
      weekday: 'short',
      timeZone: 'UTC',
    });

    const today = getTodayKey();
    const slotsByDate = new Map<string, AvailabilitySlot[]>();

    for (const slot of this.slots()) {
      if (slot.etat === 'Retire') {
        continue;
      }

      const slots = slotsByDate.get(slot.date) ?? [];

      slots.push(slot);

      slotsByDate.set(slot.date, slots);
    }

    return Array.from({ length: count }, (_, index) => {
      const key = addCalendarDays(range.start, index);
      const date = parseCalendarDate(key);

      return {
        key,
        number: date.getUTCDate(),
        label: formatter.format(date),
        currentMonth: key.slice(0, 7) === this.anchor().slice(0, 7),
        today: key === today,
        slots: (slotsByDate.get(key) ?? []).sort((a, b) =>
          a.heureDebut.localeCompare(b.heureDebut),
        ),
      };
    });
  });

  readonly startHour = computed(() => {
    const starts = this.slots()
      .filter((slot) => slot.etat !== 'Retire')
      .map((slot) => Math.floor(timeToMinutes(slot.heureDebut) / 60))
      .filter(Number.isFinite);

    return Math.max(0, Math.min(8, ...starts));
  });

  readonly endHour = computed(() => {
    const ends = this.slots()
      .filter((slot) => slot.etat !== 'Retire')
      .map((slot) =>
        Math.ceil((timeToMinutes(slot.heureDebut) + Math.max(0, slot.dureeMinutes)) / 60),
      )
      .filter(Number.isFinite);

    return Math.min(24, Math.max(18, ...ends));
  });

  readonly hours = computed(() =>
    Array.from(
      { length: this.endHour() - this.startHour() },
      (_, index) => this.startHour() + index,
    ),
  );

  readonly calendarHeight = computed(() => this.hours().length * this.hourHeight);

  getSlotTop(slot: AvailabilitySlot): number {
    return Math.max(
      0,
      ((timeToMinutes(slot.heureDebut) - this.startHour() * 60) / 60) * this.hourHeight,
    );
  }

  getSlotHeight(slot: AvailabilitySlot): number {
    const height = (slot.dureeMinutes / 60) * this.hourHeight;

    const remaining = this.calendarHeight() - this.getSlotTop(slot);

    return Math.max(0, Math.min(remaining, Math.max(12, height)));
  }

  getStatusClass(slot: AvailabilitySlot): string {
    switch (slot.etat) {
      case 'Libre':
        return 'free';

      case 'ReserveProvisoirement':
        return 'pending';

      case 'Confirme':
        return 'confirmed';

      default:
        return 'inconsistent';
    }
  }

  formatHour(hour: number): string {
    return `${String(hour).padStart(2, '0')}:00`;
  }

  selectSlot(slot: AvailabilitySlot): void {
    this.slotSelected.emit(slot.id);
  }

  selectDay(day: CalendarDay): void {
    this.daySelected.emit(day.key);
  }
}

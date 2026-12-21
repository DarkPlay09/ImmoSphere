import { ChangeDetectionStrategy, Component, computed, input, output, signal } from '@angular/core';

import { TranslatePipe } from '@ngx-translate/core';

import {
  AppointmentStatusVisual,
  getAppointmentStatusVisual,
  resolveAppointmentVisualStatus,
} from '../../../../shared/appointments/appointment-status-visual';
import { AppointmentCalendarLegendComponent } from '../../../../shared/appointments/components/appointment-calendar-legend/appointment-calendar-legend.component';
import {
  Appointment,
  getAppointmentDayKey,
} from '../../models/appointment.model';

interface CalendarDay {
  key: string;
  number: number;
  label: string;
  currentMonth: boolean;
  appointments: readonly Appointment[];
}

@Component({
  selector: 'app-appointment-calendar',
  standalone: true,
  imports: [TranslatePipe, AppointmentCalendarLegendComponent],
  templateUrl: './appointment-calendar.component.html',
  styleUrl: './appointment-calendar.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AppointmentCalendarComponent {
  readonly appointments = input.required<readonly Appointment[]>();
  readonly locale = input('fr-BE');
  readonly selectedDay = input<string | null>(null);

  readonly daySelected = output<string | null>();

  readonly todayKey = getAppointmentDayKey(new Date())!;

  readonly displayedMonth = signal(new Date(`${this.todayKey.slice(0, 7)}-01T00:00:00Z`));

  readonly monthLabel = computed(() =>
    new Intl.DateTimeFormat(this.locale(), {
      month: 'long',
      year: 'numeric',
      timeZone: 'UTC',
    }).format(this.displayedMonth()),
  );

  readonly weekdays = computed(() => {
    const formatter = new Intl.DateTimeFormat(this.locale(), {
      weekday: 'short',
      timeZone: 'UTC',
    });

    return Array.from({ length: 7 }, (_, index) =>
      formatter.format(new Date(Date.UTC(2024, 0, index + 1))),
    );
  });

  readonly appointmentsByDay = computed(() => {
    const result = new Map<string, Appointment[]>();

    for (const appointment of this.appointments()) {
      const key = getAppointmentDayKey(appointment.dateHeureUtc);

      if (!key) {
        continue;
      }

      const appointments = result.get(key) ?? [];
      appointments.push(appointment);
      result.set(key, appointments);
    }

    return result;
  });

  readonly days = computed<CalendarDay[]>(() => {
    const month = this.displayedMonth();
    const year = month.getUTCFullYear();
    const monthIndex = month.getUTCMonth();

    const firstDay = new Date(Date.UTC(year, monthIndex, 1));
    const offset = (firstDay.getUTCDay() + 6) % 7;

    const totalDays = new Date(Date.UTC(year, monthIndex + 1, 0)).getUTCDate();

    const cellCount = Math.ceil((offset + totalDays) / 7) * 7;

    const formatter = new Intl.DateTimeFormat(this.locale(), {
      dateStyle: 'full',
      timeZone: 'UTC',
    });

    return Array.from({ length: cellCount }, (_, index) => {
      const date = new Date(Date.UTC(year, monthIndex, index - offset + 1));

      const key = date.toISOString().slice(0, 10);

      return {
        key,
        number: date.getUTCDate(),
        label: formatter.format(date),
        currentMonth: date.getUTCMonth() === monthIndex,
        appointments: this.appointmentsByDay().get(key) ?? [],
      };
    });
  });

  changeMonth(offset: number): void {
    this.displayedMonth.update(
      (current) => new Date(Date.UTC(current.getUTCFullYear(), current.getUTCMonth() + offset, 1)),
    );

    this.daySelected.emit(null);
  }

  goToToday(): void {
    this.displayedMonth.set(new Date(`${this.todayKey.slice(0, 7)}-01T00:00:00Z`));

    this.daySelected.emit(this.todayKey);
  }

  selectDay(key: string): void {
    this.daySelected.emit(this.selectedDay() === key ? null : key);
  }

  formatTime(value: string): string {
    const date = new Date(value);

    if (Number.isNaN(date.getTime())) {
      return '';
    }

    return new Intl.DateTimeFormat(this.locale(), {
      hour: '2-digit',
      minute: '2-digit',
      hourCycle: 'h23',
      timeZone: 'Europe/Brussels',
    }).format(date);
  }

  getVisual(appointment: Appointment): AppointmentStatusVisual {
    return getAppointmentStatusVisual(
      resolveAppointmentVisualStatus(appointment.statut, Boolean(appointment.modificationEnAttente)),
    );
  }
}

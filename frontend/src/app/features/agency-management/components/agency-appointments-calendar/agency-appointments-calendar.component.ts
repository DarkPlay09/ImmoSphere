import { ChangeDetectionStrategy, Component, computed, inject, input, output, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { map } from 'rxjs';

import {
  AGENCY_CALENDAR_LEGEND_STATUSES,
  AppointmentStatusVisual,
} from '../../../../shared/appointments/appointment-status-visual';
import { AppointmentCalendarLegendComponent } from '../../../../shared/appointments/components/appointment-calendar-legend/appointment-calendar-legend.component';
import { toLocale } from '../../../../shared/utils/format-rating';
import { AgencyAppointmentItem } from '../../models/agency-appointments.model';
import {
  BELGIUM_TIMEZONE,
  appointmentStatusBadge,
  formatAppointmentFullDate,
  formatAppointmentTimeRange,
  personFullName,
} from '../../pages/agency-appointments/agency-appointments-view';

interface AgencyCalendarDay {
  key: string;
  number: number;
  label: string;
  currentMonth: boolean;
  appointments: AgencyAppointmentItem[];
}

/**
 * Vue calendrier mensuelle de l'agenda de l'agence (KAN-300 / KAN-441).
 * Le gestionnaire y consulte les agendas de ses agents en lecture seule ; cliquer un rendez-vous
 * ouvre son tiroir de détails sans action de modification pour les biens des collègues.
 */
@Component({
  selector: 'app-agency-appointments-calendar',
  standalone: true,
  imports: [TranslatePipe, AppointmentCalendarLegendComponent],
  templateUrl: './agency-appointments-calendar.component.html',
  styleUrl: './agency-appointments-calendar.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyAppointmentsCalendarComponent {
  private readonly translate = inject(TranslateService);
  private readonly language = toSignal(this.translate.onLangChange.pipe(map((event) => event.lang)), {
    initialValue: this.translate.getCurrentLang() || 'fr',
  });

  readonly appointments = input.required<readonly AgencyAppointmentItem[]>();
  readonly inspect = output<AgencyAppointmentItem>();
  readonly legendStatuses = AGENCY_CALENDAR_LEGEND_STATUSES;

  readonly locale = computed(() => toLocale(this.language()));
  readonly todayKey = toBelgiumDayKey(new Date());
  readonly displayedMonth = signal(new Date(`${this.todayKey.slice(0, 7)}-01T00:00:00Z`));
  readonly selectedDay = signal<string | null>(null);

  readonly monthLabel = computed(() =>
    new Intl.DateTimeFormat(this.locale(), { month: 'long', year: 'numeric', timeZone: 'UTC' }).format(
      this.displayedMonth(),
    ),
  );

  readonly weekdays = computed(() => {
    const formatter = new Intl.DateTimeFormat(this.locale(), { weekday: 'short', timeZone: 'UTC' });
    return Array.from({ length: 7 }, (_, index) => formatter.format(new Date(Date.UTC(2024, 0, index + 1))));
  });

  readonly appointmentsByDay = computed(() => {
    const grouped = new Map<string, AgencyAppointmentItem[]>();
    for (const item of this.appointments()) {
      const key = toBelgiumDayKey(new Date(item.dateTimeUtc));
      if (!key) {
        continue;
      }
      const list = grouped.get(key) ?? [];
      list.push(item);
      grouped.set(key, list);
    }
    return grouped;
  });

  readonly days = computed<AgencyCalendarDay[]>(() => {
    const month = this.displayedMonth();
    const year = month.getUTCFullYear();
    const monthIndex = month.getUTCMonth();
    const firstDay = new Date(Date.UTC(year, monthIndex, 1));
    const offset = (firstDay.getUTCDay() + 6) % 7;
    const totalDays = new Date(Date.UTC(year, monthIndex + 1, 0)).getUTCDate();
    const cellCount = Math.ceil((offset + totalDays) / 7) * 7;
    const formatter = new Intl.DateTimeFormat(this.locale(), { dateStyle: 'full', timeZone: 'UTC' });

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

  readonly selectedDayAppointments = computed(() => {
    const key = this.selectedDay();
    return key ? (this.appointmentsByDay().get(key) ?? []) : [];
  });

  changeMonth(offset: number): void {
    this.displayedMonth.update(
      (current) => new Date(Date.UTC(current.getUTCFullYear(), current.getUTCMonth() + offset, 1)),
    );
    this.selectedDay.set(null);
  }

  goToToday(): void {
    this.displayedMonth.set(new Date(`${this.todayKey.slice(0, 7)}-01T00:00:00Z`));
    this.selectedDay.set(this.todayKey);
  }

  selectDay(key: string): void {
    this.selectedDay.set(this.selectedDay() === key ? null : key);
  }

  formatTime(isoUtc: string): string {
    return new Intl.DateTimeFormat(this.locale(), {
      hour: '2-digit',
      minute: '2-digit',
      hourCycle: 'h23',
      timeZone: BELGIUM_TIMEZONE,
    }).format(new Date(isoUtc));
  }

  formatTimeRange(item: AgencyAppointmentItem): string {
    return formatAppointmentTimeRange(item.dateTimeUtc, item.durationMinutes, this.language());
  }

  formatFullDate(isoUtc: string): string {
    return formatAppointmentFullDate(isoUtc, this.language());
  }

  statusVisual(item: AgencyAppointmentItem): AppointmentStatusVisual {
    return appointmentStatusBadge(item).visual;
  }

  statusLabelKey(item: AgencyAppointmentItem): string {
    return appointmentStatusBadge(item).key;
  }

  agentName(item: AgencyAppointmentItem): string {
    return personFullName(item.agent.firstName, item.agent.lastName);
  }

  clientName(item: AgencyAppointmentItem): string {
    return personFullName(item.client.firstName, item.client.lastName);
  }
}

function toBelgiumDayKey(date: Date): string {
  if (Number.isNaN(date.getTime())) {
    return '';
  }
  const parts = new Intl.DateTimeFormat('en-CA', {
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
    timeZone: BELGIUM_TIMEZONE,
  }).formatToParts(date);
  const year = parts.find((p) => p.type === 'year')?.value;
  const month = parts.find((p) => p.type === 'month')?.value;
  const day = parts.find((p) => p.type === 'day')?.value;
  return year && month && day ? `${year}-${month}-${day}` : '';
}

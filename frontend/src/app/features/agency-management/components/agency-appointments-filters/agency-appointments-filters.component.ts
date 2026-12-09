import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

import {
  AgencyAppointmentPeriod,
  AgencyAppointmentPropertyOption,
  AgencyAppointmentTab,
  AgencyAppointmentsCounts,
  AgencyAppointmentsFilters,
  AgencyAppointmentsOption,
} from '../../models/agency-appointments.model';
import {
  activeSlotsCount,
  appointmentTabCount,
  hasActiveAppointmentFilters,
} from '../../pages/agency-appointments/agency-appointments-view';

interface TabOption {
  value: AgencyAppointmentTab;
  labelKey: string;
}

interface PeriodOption {
  value: AgencyAppointmentPeriod;
  labelKey: string;
}

const TABS: readonly TabOption[] = [
  { value: 'A_TRAITER', labelKey: 'agencyManagement.appointments.tabs.pending' },
  { value: 'A_VENIR', labelKey: 'agencyManagement.appointments.tabs.upcoming' },
  { value: 'PASSES', labelKey: 'agencyManagement.appointments.tabs.past' },
  { value: 'ANNULES', labelKey: 'agencyManagement.appointments.tabs.cancelled' },
  { value: 'REFUSES', labelKey: 'agencyManagement.appointments.tabs.refused' },
];

const PERIODS: readonly PeriodOption[] = [
  { value: 'CETTE_SEMAINE', labelKey: 'agencyManagement.appointments.filters.thisWeek' },
  { value: 'CE_MOIS', labelKey: 'agencyManagement.appointments.filters.thisMonth' },
  { value: 'MOIS_PROCHAIN', labelKey: 'agencyManagement.appointments.filters.nextMonth' },
];

/** Panneau de filtres de la page « Rendez-vous » (maquette 336:3764, mobile 392:8432). */
@Component({
  selector: 'app-agency-appointments-filters',
  standalone: true,
  imports: [TranslatePipe],
  templateUrl: './agency-appointments-filters.component.html',
  styleUrl: './agency-appointments-filters.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyAppointmentsFiltersComponent {
  readonly filters = input.required<AgencyAppointmentsFilters>();
  readonly query = input.required<string>();
  readonly counts = input.required<AgencyAppointmentsCounts>();
  readonly agents = input.required<readonly AgencyAppointmentsOption[]>();
  readonly showAgentFilter = input(true);
  readonly properties = input.required<readonly AgencyAppointmentPropertyOption[]>();

  readonly tabChange = output<AgencyAppointmentTab>();
  readonly propertyChange = output<number | null>();
  readonly agentChange = output<number | null>();
  readonly periodChange = output<AgencyAppointmentPeriod | null>();
  readonly queryChange = output<string>();
  readonly resetFilters = output<void>();

  readonly tabs = TABS;
  readonly periods = PERIODS;
  readonly activeCount = computed(() => activeSlotsCount(this.counts()));
  readonly canReset = computed(() => hasActiveAppointmentFilters(this.filters()));

  countFor(tab: AgencyAppointmentTab): number {
    return appointmentTabCount(this.counts(), tab);
  }

  onSearchInput(event: Event): void {
    this.queryChange.emit((event.target as HTMLInputElement).value);
  }

  onPropertySelect(event: Event): void {
    this.propertyChange.emit(parseOptionalId((event.target as HTMLSelectElement).value));
  }

  onAgentSelect(event: Event): void {
    this.agentChange.emit(parseOptionalId((event.target as HTMLSelectElement).value));
  }

  onPeriodSelect(event: Event): void {
    const value = (event.target as HTMLSelectElement).value;
    this.periodChange.emit(value ? (value as AgencyAppointmentPeriod) : null);
  }
}

function parseOptionalId(value: string): number | null {
  const id = Number(value);
  return value && Number.isInteger(id) && id > 0 ? id : null;
}

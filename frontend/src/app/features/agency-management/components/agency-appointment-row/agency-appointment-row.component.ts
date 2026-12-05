import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { map } from 'rxjs';

import { resolveApiImageUrl } from '../../../../shared/properties/mappers/property-search.mapper';
import { AgencyAppointmentItem } from '../../models/agency-appointments.model';
import {
  appointmentStatusBadge,
  formatAppointmentShortDate,
  formatAppointmentTimeRange,
  personFullName,
  tablePropertySubtitle,
} from '../../pages/agency-appointments/agency-appointments-view';

/** Ligne du tableau des rendez-vous de l'agence (US 26.5, maquette 336:4008). */
@Component({
  selector: 'tr[app-agency-appointment-row]',
  standalone: true,
  imports: [TranslatePipe],
  templateUrl: './agency-appointment-row.component.html',
  styleUrl: './agency-appointment-row.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyAppointmentRowComponent {
  private readonly translate = inject(TranslateService);
  private readonly language = toSignal(
    this.translate.onLangChange.pipe(map((event) => event.lang)),
    { initialValue: this.translate.getCurrentLang() || 'fr' },
  );

  readonly appointment = input.required<AgencyAppointmentItem>();
  readonly inspect = output<AgencyAppointmentItem>();

  readonly imageSrc = computed(() => resolveApiImageUrl(this.appointment().property.imageUrl));
  readonly subtitle = computed(() => tablePropertySubtitle(this.appointment().property, this.language()));
  readonly clientName = computed(() =>
    personFullName(this.appointment().client.firstName, this.appointment().client.lastName),
  );
  readonly shortDate = computed(() => formatAppointmentShortDate(this.appointment().dateTimeUtc, this.language()));
  readonly timeRange = computed(() =>
    formatAppointmentTimeRange(this.appointment().dateTimeUtc, this.appointment().durationMinutes, this.language()),
  );
  readonly agentName = computed(() =>
    personFullName(this.appointment().agent.firstName, this.appointment().agent.lastName),
  );
  readonly badge = computed(() => appointmentStatusBadge(this.appointment()));
}

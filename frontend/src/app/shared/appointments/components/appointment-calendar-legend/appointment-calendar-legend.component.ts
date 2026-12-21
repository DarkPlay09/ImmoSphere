import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

import {
  AppointmentStatusVisual,
  AppointmentVisualStatus,
  DEFAULT_CALENDAR_LEGEND_STATUSES,
  getAppointmentStatusVisual,
} from '../../appointment-status-visual';

/**
 * Légende partagée des statuts du calendrier de rendez-vous (KAN-441).
 * Chaque entrée associe une couleur contrastée, un symbole distinct et un libellé texte traduit.
 */
@Component({
  selector: 'app-appointment-calendar-legend',
  standalone: true,
  imports: [TranslatePipe],
  templateUrl: './appointment-calendar-legend.component.html',
  styleUrl: './appointment-calendar-legend.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AppointmentCalendarLegendComponent {
  readonly statuses = input<readonly AppointmentVisualStatus[]>(DEFAULT_CALENDAR_LEGEND_STATUSES);

  readonly items = computed<readonly AppointmentStatusVisual[]>(() =>
    this.statuses().map((status) => getAppointmentStatusVisual(status)),
  );
}

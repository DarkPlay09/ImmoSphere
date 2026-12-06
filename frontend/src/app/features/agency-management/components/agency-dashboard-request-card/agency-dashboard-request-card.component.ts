import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { map } from 'rxjs';

import { resolveApiImageUrl } from '../../../../shared/properties/mappers/property-search.mapper';
import { AgencyAppointmentItem } from '../../models/agency-appointments.model';
import {
  cardPropertyLocation,
  formatAppointmentTimeRange,
  personFullName,
} from '../../pages/agency-appointments/agency-appointments-view';
import {
  appointmentRequestQueryParams,
  formatRequestDate,
} from '../../pages/agency-dashboard/agency-dashboard-view';

/**
 * Demande de visite en attente sur le tableau de bord (maquette 336:130, mobile 392:4725).
 * « Traiter la demande » ouvre le tiroir de la page « Rendez-vous » (US 26.4) ; « Voir le bien » la fiche publique.
 */
@Component({
  selector: 'app-agency-dashboard-request-card',
  standalone: true,
  imports: [RouterLink, TranslatePipe],
  templateUrl: './agency-dashboard-request-card.component.html',
  styleUrl: './agency-dashboard-request-card.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyDashboardRequestCardComponent {
  private readonly translate = inject(TranslateService);
  private readonly language = toSignal(this.translate.onLangChange.pipe(map((event) => event.lang)), {
    initialValue: this.translate.getCurrentLang() || 'fr',
  });

  readonly request = input.required<AgencyAppointmentItem>();

  readonly imageSrc = computed(() => resolveApiImageUrl(this.request().property.imageUrl));
  readonly location = computed(() => cardPropertyLocation(this.request().property));
  readonly clientName = computed(() => personFullName(this.request().client.firstName, this.request().client.lastName));
  readonly agentName = computed(() => personFullName(this.request().agent.firstName, this.request().agent.lastName));
  readonly date = computed(() => formatRequestDate(this.request().dateTimeUtc, this.language()));
  readonly timeRange = computed(() =>
    formatAppointmentTimeRange(this.request().dateTimeUtc, this.request().durationMinutes, this.language()),
  );
  readonly treatQueryParams = computed(() => appointmentRequestQueryParams(this.request().id));
}

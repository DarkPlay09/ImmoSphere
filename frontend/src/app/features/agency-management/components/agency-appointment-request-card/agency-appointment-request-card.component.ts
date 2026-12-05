import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { map } from 'rxjs';

import { AvatarComponent } from '../../../../shared/ui/avatar/avatar.component';
import { resolveApiImageUrl } from '../../../../shared/properties/mappers/property-search.mapper';
import { AgencyAppointmentItem } from '../../models/agency-appointments.model';
import { formatPrice } from '../../pages/agency-listings/agency-listings-view';
import {
  appointmentStatusBadge,
  canTreatAppointment,
  cardPropertyLocation,
  cardPropertySpecs,
  formatAppointmentFullDate,
  formatAppointmentTimeRange,
  personFullName,
  personInitials,
} from '../../pages/agency-appointments/agency-appointments-view';

/**
 * Carte d'une demande de visite prioritaire à traiter (US 26.4, maquette 336:3824, mobile 392:8492).
 * Les boutons Confirmer / Refuser restent inactifs si le bien appartient à un autre agent de l'agence.
 */
@Component({
  selector: 'app-agency-appointment-request-card',
  standalone: true,
  imports: [RouterLink, TranslatePipe, AvatarComponent],
  templateUrl: './agency-appointment-request-card.component.html',
  styleUrl: './agency-appointment-request-card.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyAppointmentRequestCardComponent {
  private readonly translate = inject(TranslateService);
  private readonly language = toSignal(
    this.translate.onLangChange.pipe(map((event) => event.lang)),
    { initialValue: this.translate.getCurrentLang() || 'fr' },
  );

  readonly appointment = input.required<AgencyAppointmentItem>();
  readonly busy = input(false);

  readonly inspect = output<AgencyAppointmentItem>();
  readonly confirm = output<AgencyAppointmentItem>();
  readonly refuse = output<AgencyAppointmentItem>();

  readonly location = computed(() => cardPropertyLocation(this.appointment().property));
  readonly price = computed(() => {
    const amount = this.appointment().property.price;
    return amount === null ? null : formatPrice(amount, this.language());
  });
  readonly specs = computed(() =>
    cardPropertySpecs(this.appointment().property, this.translate.instant('agencyManagement.appointments.pebPrefix')),
  );
  readonly fullDate = computed(() => formatAppointmentFullDate(this.appointment().dateTimeUtc, this.language()));
  readonly timeRange = computed(() =>
    formatAppointmentTimeRange(this.appointment().dateTimeUtc, this.appointment().durationMinutes, this.language()),
  );
  readonly badge = computed(() => appointmentStatusBadge(this.appointment()));
  readonly clientName = computed(() =>
    personFullName(this.appointment().client.firstName, this.appointment().client.lastName),
  );
  readonly clientInitials = computed(() =>
    personInitials(this.appointment().client.firstName, this.appointment().client.lastName),
  );
  readonly agentName = computed(() =>
    personFullName(this.appointment().agent.firstName, this.appointment().agent.lastName),
  );
  readonly agentInitials = computed(() =>
    personInitials(this.appointment().agent.firstName, this.appointment().agent.lastName),
  );
  readonly agentPhoto = computed(() => resolveApiImageUrl(this.appointment().agent.photoUrl));
  readonly treatable = computed(() => canTreatAppointment(this.appointment()));

  onConfirm(): void {
    if (this.treatable() && !this.busy()) {
      this.confirm.emit(this.appointment());
    }
  }

  onRefuse(): void {
    if (this.treatable() && !this.busy()) {
      this.refuse.emit(this.appointment());
    }
  }
}

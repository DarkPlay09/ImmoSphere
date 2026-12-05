import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { map } from 'rxjs';

import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { DrawerComponent } from '../../../../shared/ui/drawer/drawer.component';
import { resolveApiImageUrl } from '../../../../shared/properties/mappers/property-search.mapper';
import { AgencyAppointmentItem } from '../../models/agency-appointments.model';
import { formatPrice } from '../../pages/agency-listings/agency-listings-view';
import {
  appointmentStatusBadge,
  canTreatAppointment,
  drawerPropertyAddress,
  formatAppointmentShortDate,
  formatAppointmentTimeRange,
  isPendingUpcoming,
  personFullName,
  personInitials,
  relativeDayLabel,
} from '../../pages/agency-appointments/agency-appointments-view';

/**
 * Tiroir latéral « Traiter la demande de visite » / « Détail du rendez-vous » (maquette 336:2905).
 * Réutilise `app-drawer`. Les boutons Confirmer / Refuser ne sont actifs que si le gestionnaire est
 * l'annonceur du bien et que la demande est en attente à venir (règle UC11).
 */
@Component({
  selector: 'app-agency-appointment-drawer',
  standalone: true,
  imports: [TranslatePipe, AlertComponent, DrawerComponent],
  templateUrl: './agency-appointment-drawer.component.html',
  styleUrl: './agency-appointment-drawer.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyAppointmentDrawerComponent {
  private readonly translate = inject(TranslateService);
  private readonly language = toSignal(
    this.translate.onLangChange.pipe(map((event) => event.lang)),
    { initialValue: this.translate.getCurrentLang() || 'fr' },
  );

  readonly appointment = input.required<AgencyAppointmentItem>();
  readonly submitting = input(false);
  readonly errorKey = input<string | null>(null);

  readonly closed = output<void>();
  readonly confirm = output<AgencyAppointmentItem>();
  readonly refuse = output<AgencyAppointmentItem>();

  readonly pending = computed(() => isPendingUpcoming(this.appointment()));
  readonly treatable = computed(() => canTreatAppointment(this.appointment()));
  readonly badge = computed(() => appointmentStatusBadge(this.appointment()));
  readonly titleKey = computed(() =>
    this.pending()
      ? 'agencyManagement.appointments.drawer.treatTitle'
      : 'agencyManagement.appointments.drawer.detailTitle',
  );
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
  readonly imageSrc = computed(() => resolveApiImageUrl(this.appointment().property.imageUrl));
  readonly price = computed(() => {
    const amount = this.appointment().property.price;
    return amount === null ? null : formatPrice(amount, this.language());
  });
  readonly address = computed(() => drawerPropertyAddress(this.appointment().property));
  readonly shortDate = computed(() => formatAppointmentShortDate(this.appointment().dateTimeUtc, this.language()));
  readonly relativeDay = computed(() => relativeDayLabel(this.appointment().dateTimeUtc));
  readonly timeRange = computed(() =>
    formatAppointmentTimeRange(this.appointment().dateTimeUtc, this.appointment().durationMinutes, this.language()),
  );

  onClose(): void {
    if (!this.submitting()) {
      this.closed.emit();
    }
  }

  onConfirm(): void {
    if (this.treatable() && !this.submitting()) {
      this.confirm.emit(this.appointment());
    }
  }

  onRefuse(): void {
    if (this.treatable() && !this.submitting()) {
      this.refuse.emit(this.appointment());
    }
  }
}

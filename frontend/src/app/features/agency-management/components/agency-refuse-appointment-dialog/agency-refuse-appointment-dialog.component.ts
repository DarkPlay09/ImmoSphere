import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';

import { ConfirmDialogComponent } from '../../../../shared/ui/confirm-dialog/confirm-dialog.component';
import { AgencyAppointmentItem } from '../../models/agency-appointments.model';

const UNTITLED_PROPERTY_KEY = 'agencyManagement.appointments.untitledProperty';

/**
 * Confirmation du refus d'une demande de visite (I1), comme pour les autres actions sensibles de l'espace
 * (retrait d'un agent, résiliation). Annuler ne change rien ; confirmer rend la main à la page, qui appelle l'API.
 */
@Component({
  selector: 'app-agency-refuse-appointment-dialog',
  standalone: true,
  imports: [ConfirmDialogComponent],
  templateUrl: './agency-refuse-appointment-dialog.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyRefuseAppointmentDialogComponent {
  private readonly translate = inject(TranslateService);

  /** Demande à refuser ; la fenêtre est ouverte tant qu'elle est définie. */
  readonly appointment = input<AgencyAppointmentItem | null>(null);

  readonly confirmed = output<AgencyAppointmentItem>();
  readonly cancelled = output<void>();

  readonly descriptionParams = computed<Record<string, string>>(() => {
    const appointment = this.appointment();
    if (!appointment) {
      return {} as Record<string, string>;
    }
    const { client, property } = appointment;
    return {
      client: `${client.firstName} ${client.lastName}`.trim(),
      property: property.title || (this.translate.instant(UNTITLED_PROPERTY_KEY) as string),
    };
  });

  confirm(): void {
    const appointment = this.appointment();
    if (appointment) {
      this.confirmed.emit(appointment);
    }
  }
}

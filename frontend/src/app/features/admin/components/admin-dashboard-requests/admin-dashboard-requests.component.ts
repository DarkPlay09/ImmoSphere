import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

import type { ProRequestSummary } from '../../models/admin-content.model';
import { adminInitials } from '../../pages/admin-administrators/admin-administrators-view';
import { requesterFullName } from '../../pages/admin-content-view';
import { formatLocation, formatShortDate } from '../../pages/admin-moderation-view';

/**
 * Bloc « Demandes de validation à traiter » du tableau de bord (maquette 323:2597) :
 * les demandes en attente les plus récentes, chacune avec un bouton « Examiner ».
 */
@Component({
  selector: 'app-admin-dashboard-requests',
  standalone: true,
  imports: [RouterLink, TranslatePipe],
  templateUrl: './admin-dashboard-requests.component.html',
  styleUrl: './admin-dashboard-requests.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminDashboardRequestsComponent {
  readonly requests = input.required<readonly ProRequestSummary[]>();
  readonly pendingCount = input.required<number>();
  readonly language = input.required<string>();
  readonly examine = output<ProRequestSummary>();

  fullName(request: ProRequestSummary): string {
    return requesterFullName(request);
  }

  initials(request: ProRequestSummary): string {
    return adminInitials({ prenom: request.demandeurPrenom, nom: request.demandeurNom });
  }

  location(request: ProRequestSummary): string {
    return formatLocation(request.localite, request.codePostal);
  }

  date(request: ProRequestSummary): string | null {
    return formatShortDate(request.dateDemandeUtc, this.language());
  }
}

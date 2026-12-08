import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

import { DashboardStatCard } from '../../pages/agency-dashboard/agency-dashboard-view';

/** Carte de chiffre du tableau de bord (maquette 336:46) : libellé, valeur, icône et lien vers la page concernée. */
@Component({
  selector: 'app-agency-dashboard-stat-card',
  standalone: true,
  imports: [RouterLink, TranslatePipe],
  templateUrl: './agency-dashboard-stat-card.component.html',
  styleUrl: './agency-dashboard-stat-card.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyDashboardStatCardComponent {
  readonly card = input.required<DashboardStatCard>();
}

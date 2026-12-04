import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

import { AGENCY_TEAM_ROLES, AgencyTeamRole } from '../../models/agency-team.model';

/** Barre de recherche et filtre de rôle de l'équipe (maquette 336:4256). Le délai de recherche est géré par la page. */
@Component({
  selector: 'app-agency-team-toolbar',
  standalone: true,
  imports: [TranslatePipe],
  templateUrl: './agency-team-toolbar.component.html',
  styleUrl: './agency-team-toolbar.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyTeamToolbarComponent {
  readonly query = input('');
  readonly role = input<AgencyTeamRole | null>(null);

  readonly queryChange = output<string>();
  readonly roleChange = output<AgencyTeamRole | null>();

  readonly roles = AGENCY_TEAM_ROLES;

  onQueryInput(event: Event): void {
    this.queryChange.emit((event.target as HTMLInputElement).value);
  }

  onRoleChange(event: Event): void {
    const value = (event.target as HTMLSelectElement).value;
    this.roleChange.emit(AGENCY_TEAM_ROLES.find((role) => role === value) ?? null);
  }
}

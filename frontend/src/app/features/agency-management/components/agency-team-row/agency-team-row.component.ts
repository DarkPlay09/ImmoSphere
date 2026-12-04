import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

import { resolveApiImageUrl } from '../../../../shared/properties/mappers/property-search.mapper';
import { AvatarComponent } from '../../../../shared/ui/avatar/avatar.component';
import { AgencyTeamMember } from '../../models/agency-team.model';
import { memberFullName, memberInitials, propertiesCountKey } from '../../pages/agency-team/agency-team-view';

/**
 * Ligne d'un agent dans le tableau de l'équipe (maquette 336:4284).
 * Les actions (profil, modification, menu) relèvent de l'UC27 ou d'une page absente : visibles mais inactives.
 */
@Component({
  selector: 'tr[app-agency-team-row]',
  standalone: true,
  imports: [TranslatePipe, AvatarComponent],
  templateUrl: './agency-team-row.component.html',
  styleUrl: './agency-team-row.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyTeamRowComponent {
  readonly member = input.required<AgencyTeamMember>();

  readonly fullName = computed(() => memberFullName(this.member()));
  readonly initials = computed(() => memberInitials(this.member()));
  readonly photoSrc = computed(() => resolveApiImageUrl(this.member().photoUrl));
  readonly isManager = computed(() => this.member().role === 'AGENT_GESTIONNAIRE');
  readonly isActive = computed(() => this.member().status === 'ACTIF');
  readonly propertiesKey = computed(() => propertiesCountKey(this.member().assignedPropertiesCount));
}

import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

import { AGENCY_MANAGEMENT_ROOT } from '../../../../layout/agency-management-layout/agency-management-navigation';
import { resolveApiImageUrl } from '../../../../shared/properties/mappers/property-search.mapper';
import { AvatarComponent } from '../../../../shared/ui/avatar/avatar.component';
import { AgencyTeamMember } from '../../models/agency-team.model';
import { AgencyTeamRowMenuComponent } from '../agency-team-row-menu/agency-team-row-menu.component';
import { memberFullName, memberInitials, propertiesCountKey } from '../../pages/agency-team/agency-team-view';

/**
 * Ligne d'un agent dans le tableau de l'équipe (maquette 336:4284).
 * Le menu « ⋮ » permet de définir l'agent comme gestionnaire (US 27.3) ou de le retirer (UC27) ;
 * le profil et la modification n'existent pas encore : ces deux actions restent visibles mais inactives.
 */
@Component({
  selector: 'tr[app-agency-team-row]',
  standalone: true,
  imports: [RouterLink, TranslatePipe, AvatarComponent, AgencyTeamRowMenuComponent],
  templateUrl: './agency-team-row.component.html',
  styleUrl: './agency-team-row.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyTeamRowComponent {
  readonly member = input.required<AgencyTeamMember>();
  /** Faux pour la ligne de l'utilisateur connecté : il ne peut pas se retirer lui-même. */
  readonly removable = input(true);
  /** Vrai uniquement pour un autre gestionnaire de l'agence (N4 / D1). */
  readonly demotable = input(false);
  readonly previewRequested = output<AgencyTeamMember>();
  readonly removeRequested = output<AgencyTeamMember>();
  readonly promoteRequested = output<AgencyTeamMember>();
  readonly demoteRequested = output<AgencyTeamMember>();

  /** La pastille « N biens » ouvre les annonces de l'agence filtrées sur cet agent (US 26.3). */
  readonly listingsRoute = `${AGENCY_MANAGEMENT_ROOT}/properties`;

  readonly fullName = computed(() => memberFullName(this.member()));
  readonly initials = computed(() => memberInitials(this.member()));
  readonly photoSrc = computed(() => resolveApiImageUrl(this.member().photoUrl));
  readonly isManager = computed(() => this.member().role === 'AGENT_GESTIONNAIRE');
  readonly isActive = computed(() => this.member().status === 'ACTIF');
  readonly propertiesKey = computed(() => propertiesCountKey(this.member().assignedPropertiesCount));
}

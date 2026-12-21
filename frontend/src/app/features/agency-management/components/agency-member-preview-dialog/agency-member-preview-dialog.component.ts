import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

import { AGENCY_MANAGEMENT_ROOT } from '../../../../layout/agency-management-layout/agency-management-navigation';
import { resolveApiImageUrl } from '../../../../shared/properties/mappers/property-search.mapper';
import { AvatarComponent } from '../../../../shared/ui/avatar/avatar.component';
import { ModalComponent } from '../../../../shared/ui/modal/modal.component';
import { resolveServiceKey } from '../../../agencies/utils/agence-labels';
import { AgencyTeamMember } from '../../models/agency-team.model';
import { memberFullName, memberInitials, propertiesCountKey } from '../../pages/agency-team/agency-team-view';

/**
 * Aperçu en lecture seule d'un membre de l'équipe (N4) à partir des données déjà chargées
 * (sans appel API supplémentaire) : photo, nom, rôle, statut, contact professionnel, biens et services de l'agence.
 */
@Component({
  selector: 'app-agency-member-preview-dialog',
  standalone: true,
  imports: [RouterLink, TranslatePipe, AvatarComponent, ModalComponent],
  templateUrl: './agency-member-preview-dialog.component.html',
  styleUrl: './agency-member-preview-dialog.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyMemberPreviewDialogComponent {
  readonly member = input<AgencyTeamMember | null>(null);
  readonly agencyName = input('');
  readonly agencyServices = input<readonly string[]>([]);
  readonly closed = output<void>();

  readonly listingsRoute = `${AGENCY_MANAGEMENT_ROOT}/properties`;

  readonly fullName = computed(() => {
    const current = this.member();
    return current ? memberFullName(current) : '';
  });
  readonly initials = computed(() => {
    const current = this.member();
    return current ? memberInitials(current) : '';
  });
  readonly photoSrc = computed(() => resolveApiImageUrl(this.member()?.photoUrl ?? null));
  readonly isManager = computed(() => this.member()?.role === 'AGENT_GESTIONNAIRE');
  readonly isActive = computed(() => this.member()?.status === 'ACTIF');
  readonly propertiesKey = computed(() => propertiesCountKey(this.member()?.assignedPropertiesCount ?? 0));
  readonly serviceLabelKeys = computed(() =>
    this.agencyServices().map((code) => resolveServiceKey(code) ?? code),
  );
}

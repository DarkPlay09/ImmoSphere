import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

import { AvatarComponent } from '../../../../shared/ui/avatar/avatar.component';
import { getMonogram } from '../../../../shared/utils/profile-initials';
import { AgencyTeamCandidate } from '../../models/agency-team-membership.model';
import { candidateBlockedKey, candidateStatusKey, canBeAdded } from '../agency-add-agent-dialog/agency-add-agent-view';

/**
 * Professionnel trouvé (maquette 336:4752) : initiales, nom, situation, rôle, e-mail et sélection.
 * Un professionnel déjà rattaché n'est pas sélectionnable : la raison est affichée sous la carte.
 */
@Component({
  selector: 'app-agency-candidate-card',
  standalone: true,
  imports: [TranslatePipe, AvatarComponent],
  templateUrl: './agency-candidate-card.component.html',
  styleUrl: './agency-candidate-card.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyCandidateCardComponent {
  readonly candidate = input.required<AgencyTeamCandidate>();
  readonly selected = input(false);
  readonly selectedChange = output<boolean>();

  readonly fullName = computed(() => `${this.candidate().firstName} ${this.candidate().lastName}`.trim());
  readonly initials = computed(() => getMonogram(this.fullName()));
  readonly selectable = computed(() => canBeAdded(this.candidate()));
  readonly statusKey = computed(() => candidateStatusKey(this.candidate().status));
  readonly blockedKey = computed(() => candidateBlockedKey(this.candidate().status));

  onToggle(event: Event): void {
    this.selectedChange.emit((event.target as HTMLInputElement).checked);
  }
}

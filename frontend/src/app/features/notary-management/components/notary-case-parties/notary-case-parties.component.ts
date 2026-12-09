import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

import { RouterLink } from '@angular/router';

import { TranslatePipe } from '@ngx-translate/core';

import { AvatarComponent } from '../../../../shared/ui/avatar/avatar.component';

import { EmptyStateComponent } from '../../../../shared/ui/empty-state/empty-state.component';

import type { NotaryCaseDetail } from '../../models/notary-case-detail.model';

import {
  NOTARY_CASE_PARTIES_KEYS,
  NOTARY_CASE_PARTIES_ICONS,
  notaryPartyCards,
} from './notary-case-parties-view';

@Component({
  selector: 'app-notary-case-parties',

  standalone: true,

  imports: [RouterLink, TranslatePipe, AvatarComponent, EmptyStateComponent],

  templateUrl: './notary-case-parties.component.html',

  styleUrl: './notary-case-parties.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotaryCasePartiesComponent {
  readonly keys = NOTARY_CASE_PARTIES_KEYS;

  readonly icons = NOTARY_CASE_PARTIES_ICONS;

  // ==========================================
  // DONNÉES FOURNIES PAR LA PAGE PARENTE
  // ==========================================

  readonly caseData = input<NotaryCaseDetail | null>(null);

  readonly preview = input(false);

  // ==========================================
  // PARTIES DU DOSSIER
  // ==========================================

  readonly parties = computed(() => (this.preview() ? null : (this.caseData()?.parties ?? null)));

  readonly cards = computed(() =>
    notaryPartyCards(
      this.parties(),

      this.preview(),
    ),
  );

  // ==========================================
  // ÉTAT VIDE
  // ==========================================

  readonly emptyTitleKey = computed(() =>
    this.parties() === null ? `${this.keys}.unavailable` : `${this.keys}.empty`,
  );

  // ==========================================
  // NAVIGATION
  // ==========================================

  readonly clientDetailRoute = '/notary/clients/detail';
}

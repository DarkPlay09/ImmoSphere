import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

import { Avis } from '../../models/avis.model';
import { pluralKey } from '../../utils/avis-format';
import { AvisCardComponent } from '../avis-card/avis-card.component';

/**
 * Liste d'avis avec « Voir plus d'avis ». Composant de présentation : le chargement des pages
 * est fait par le parent, qui reçoit `loadMore` (« Voir plus » et « Réessayer » après une erreur).
 */
@Component({
  selector: 'app-avis-list',
  standalone: true,
  imports: [AvisCardComponent, TranslatePipe],
  templateUrl: './avis-list.component.html',
  styleUrl: './avis-list.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AvisListComponent {
  readonly reviews = input.required<Avis[]>();

  /** Nombre total d'avis, toutes pages confondues. */
  readonly reviewCount = input.required<number>();

  readonly hasMore = input(false);

  /** Page suivante en cours de chargement. */
  readonly loadingMore = input(false);

  /** Échec du chargement de la page suivante (les avis déjà affichés restent visibles). */
  readonly loadMoreError = input(false);

  /** Message de liste vide (« Cette agence… » par défaut). */
  readonly emptyKey = input('avis.list.empty');

  readonly loadMore = output<void>();
  readonly reportRequested = output<Avis>();

  readonly shownKey = computed(() => pluralKey('avis.list.shown', this.reviewCount()));

  requestMore(): void {
    if (!this.loadingMore()) {
      this.loadMore.emit();
    }
  }
}

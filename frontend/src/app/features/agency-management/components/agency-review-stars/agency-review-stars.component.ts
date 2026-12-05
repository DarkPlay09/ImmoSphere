import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';

import { toStarFills } from '../../../../shared/avis/utils/avis-rating';
import { formatRating } from '../../../../shared/utils/format-rating';

const ICONS = 'icons/agency-reviews';

/** Taille des étoiles de la maquette : 20 × 19 pour la note globale, 15 × 14,25 pour une carte d'avis. */
const SIZES = {
  score: { width: 20, height: 19 },
  card: { width: 15, height: 14.25 },
} as const;

/** Icônes de la maquette (étoiles orange) ; la demi-étoile n'existe qu'à la taille de la note globale. */
const SOURCES = {
  score: { full: `${ICONS}/score-star-full.svg`, half: `${ICONS}/score-star-half.svg`, empty: `${ICONS}/star-empty.svg` },
  card: { full: `${ICONS}/star-full.svg`, half: `${ICONS}/star-full.svg`, empty: `${ICONS}/star-empty.svg` },
} as const;

/**
 * Note en étoiles de l'espace de gestion, avec le même remplissage que les avis publics (`toStarFills`).
 * Les étoiles sont décoratives : le nom accessible annonce la note (« Note de 4,7 sur 5 »).
 */
@Component({
  selector: 'app-agency-review-stars',
  standalone: true,
  imports: [TranslatePipe],
  template: `
    <span
      class="review-stars review-stars--{{ size() }}"
      role="img"
      [attr.aria-label]="'avis.stars.label' | translate: { rating: label() }"
    >
      @for (src of icons(); track $index) {
        <img [src]="src" alt="" [width]="dimensions().width" [height]="dimensions().height" />
      }
    </span>
  `,
  styles: `
    .review-stars {
      display: inline-flex;
      align-items: center;

      &--score {
        gap: 4px;
      }
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyReviewStarsComponent {
  private readonly translate = inject(TranslateService);

  readonly rating = input.required<number>();
  readonly size = input<keyof typeof SIZES>('card');

  readonly dimensions = computed(() => SIZES[this.size()]);
  readonly icons = computed(() => toStarFills(this.rating()).map((fill) => SOURCES[this.size()][fill]));
  readonly label = computed(() => formatRating(this.rating(), this.translate.currentLang()));
}

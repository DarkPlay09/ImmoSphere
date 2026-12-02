import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';

import { AvisStarsComponent } from '../../../../shared/avis/components/avis-stars/avis-stars.component';
import { AvisBienStore } from '../../../../shared/avis/services/avis-bien.store';
import { pluralKey } from '../../../../shared/avis/utils/avis-format';
import { formatRating } from '../../../../shared/utils/format-rating';

/**
 * Note moyenne du vendeur du bien dans la carte « Agent du bien » (UC9, US 9.2) : étoiles, « 4,7 / 5 » et nombre d'avis.
 * Lit le chargement partagé fourni par la page du bien (`AvisBienStore`), sans requête supplémentaire.
 */
@Component({
  selector: 'app-property-seller-rating',
  standalone: true,
  imports: [AvisStarsComponent, TranslatePipe],
  templateUrl: './property-seller-rating.component.html',
  styleUrl: './property-seller-rating.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PropertySellerRatingComponent {
  private readonly translate = inject(TranslateService);

  readonly store = inject(AvisBienStore);

  /** Note moyenne mise en forme et clé du nombre d'avis ; `null` sans avis. */
  readonly score = computed(() => {
    const summary = this.store.summary();
    if (summary?.averageRating == null) {
      return null;
    }
    return {
      value: summary.averageRating,
      label: formatRating(summary.averageRating, this.translate.currentLang()),
      count: summary.reviewCount,
      countKey: pluralKey('avis.seller.reviews', summary.reviewCount),
    };
  });
}

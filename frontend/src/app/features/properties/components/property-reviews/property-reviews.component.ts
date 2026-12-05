import { ChangeDetectionStrategy, Component, computed, effect, inject, input, untracked } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

import { AvisCardComponent } from '../../../../shared/avis/components/avis-card/avis-card.component';
import { PublicAvisReportHostComponent } from '../../../../shared/avis/components/avis-report-dialog/public-avis-report-host.component';
import { AvisBienStore } from '../../../../shared/avis/services/avis-bien.store';
import { pluralKey } from '../../../../shared/avis/utils/avis-format';

/** Nombre d'avis les plus récents affichés sur la page du bien (maquette : deux cartes). */
export const RECENT_REVIEWS_COUNT = 2;

/**
 * Section « Avis récents des acquéreurs » (UC9) : les avis les plus récents du vendeur du bien et
 * le lien « Voir les x avis ». Lance le chargement partagé fourni par la page (`AvisBienStore`),
 * également lu par la note de la carte « Agent du bien ».
 */
@Component({
  selector: 'app-property-reviews',
  imports: [AvisCardComponent, PublicAvisReportHostComponent, RouterLink, TranslatePipe],
  templateUrl: './property-reviews.component.html',
  styleUrl: './property-reviews.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PropertyReviewsComponent {
  readonly store = inject(AvisBienStore);

  readonly propertyId = input.required<number>();

  readonly recentReviews = computed(() => this.store.reviews().slice(0, RECENT_REVIEWS_COUNT));

  readonly reviewCount = computed(() => this.store.summary()?.reviewCount ?? 0);

  readonly seeAllKey = computed(() => pluralKey('avis.seller.seeAll', this.reviewCount()));

  constructor() {
    // Un chargement par bien affiché, et à nouveau si l'identifiant change.
    effect(() => {
      const propertyId = this.propertyId();
      untracked(() => this.store.load(propertyId));
    });
  }
}

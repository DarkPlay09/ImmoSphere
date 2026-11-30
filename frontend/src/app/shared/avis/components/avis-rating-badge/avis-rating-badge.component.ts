import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';

import { formatRating } from '../../../../features/agencies/utils/format-rating';
import { AvisSummary } from '../../models/avis.model';
import { pluralKey } from '../../utils/avis-format';
import { AvisStarsComponent } from '../avis-stars/avis-stars.component';

/** Note compacte d'en-tête : « 4,7 / 5 », étoiles et nombre d'avis (carte de profil d'une agence). */
@Component({
  selector: 'app-avis-rating-badge',
  standalone: true,
  imports: [AvisStarsComponent, TranslatePipe],
  templateUrl: './avis-rating-badge.component.html',
  styleUrl: './avis-rating-badge.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AvisRatingBadgeComponent {
  private readonly translate = inject(TranslateService);

  readonly summary = input.required<AvisSummary>();

  /** Note moyenne et sa mise en forme ; `null` sans avis. */
  readonly score = computed(() => {
    const average = this.summary().averageRating;
    return average === null ? null : { value: average, label: formatRating(average, this.translate.currentLang()) };
  });

  readonly reviewsKey = computed(() => pluralKey('avis.badge.reviews', this.summary().reviewCount));
}

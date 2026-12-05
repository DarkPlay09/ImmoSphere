import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';

import { pluralKey } from '../../../../shared/avis/utils/avis-format';
import { formatRating } from '../../../../shared/utils/format-rating';
import { AgencyReviewsPage } from '../../models/agency-reviews.model';
import {
  GAUGE_CIRCUMFERENCE,
  GAUGE_RADIUS,
  REVIEWS_KEYS,
  distributionRows,
  gaugeDashOffset,
} from '../../pages/agency-reviews/agency-reviews-view';
import { AgencyReviewStarsComponent } from '../agency-review-stars/agency-review-stars.component';

/**
 * Note globale, répartition des notes et carte « Engagement client » (maquette 336:4911, mobile 392:9570).
 * La note et la répartition viennent de l'API, identiques à la page publique ; le taux de réponse porte sur
 * tous les avis de l'agence.
 */
@Component({
  selector: 'app-agency-reviews-summary',
  standalone: true,
  imports: [TranslatePipe, AgencyReviewStarsComponent],
  templateUrl: './agency-reviews-summary.component.html',
  styleUrl: './agency-reviews-summary.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyReviewsSummaryComponent {
  private readonly translate = inject(TranslateService);

  readonly summary = input.required<AgencyReviewsPage>();

  readonly gaugeRadius = GAUGE_RADIUS;
  readonly gaugeCircumference = GAUGE_CIRCUMFERENCE;

  /** Note moyenne et sa mise en forme ; `null` sans avis. */
  readonly score = computed(() => {
    const average = this.summary().averageRating;
    return average === null ? null : { value: average, label: formatRating(average, this.translate.currentLang()) };
  });

  readonly verifiedKey = computed(() => pluralKey(`${REVIEWS_KEYS}.summary.verified`, this.summary().reviewCount));
  readonly certifiedKey = computed(() => pluralKey(`${REVIEWS_KEYS}.summary.certified`, this.summary().reviewCount));
  readonly answeredKey = computed(() => pluralKey(`${REVIEWS_KEYS}.summary.answeredOf`, this.summary().answeredCount));
  readonly rows = computed(() => distributionRows(this.summary().ratingDistribution, this.summary().reviewCount));
  readonly dashOffset = computed(() => gaugeDashOffset(this.summary().responseRate));
}

import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';

import { formatRating } from '../../../agences/utils/format-rating';
import { AvisSummary } from '../../models/avis.model';
import { pluralKey } from '../../utils/avis-format';
import { reputationKey, toDistributionRows } from '../../utils/avis-rating';
import { AvisStarsComponent } from '../avis-stars/avis-stars.component';

/** Note moyenne, réputation, nombre d'avis et répartition des notes (section « Avis »). */
@Component({
  selector: 'app-avis-summary',
  standalone: true,
  imports: [AvisStarsComponent, TranslatePipe],
  templateUrl: './avis-summary.component.html',
  styleUrl: './avis-summary.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AvisSummaryComponent {
  private readonly translate = inject(TranslateService);

  readonly summary = input.required<AvisSummary>();

  readonly average = computed(() => this.summary().averageRating);

  readonly averageLabel = computed(() => {
    const average = this.average();
    return average === null ? '' : formatRating(average, this.translate.currentLang());
  });

  readonly reputationKey = computed(() => {
    const average = this.average();
    return average === null ? '' : reputationKey(average);
  });

  readonly basedOnKey = computed(() => pluralKey('avis.summary.basedOn', this.summary().reviewCount));

  readonly rows = computed(() =>
    toDistributionRows(this.summary().ratingDistribution, this.summary().reviewCount).map((row) => ({
      ...row,
      labelKey: pluralKey('avis.summary.distributionRow', row.rating),
    })),
  );
}

import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';

import { formatRating } from '../../../../features/agencies/utils/format-rating';
import { toStarFills } from '../../utils/avis-rating';

/**
 * Note en étoiles (pleines, demie, vides). Les étoiles sont décoratives : le nom accessible
 * annonce la note (« Note de 4,3 sur 5 »).
 */
@Component({
  selector: 'app-avis-stars',
  standalone: true,
  imports: [TranslatePipe],
  templateUrl: './avis-stars.component.html',
  styleUrl: './avis-stars.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AvisStarsComponent {
  private readonly translate = inject(TranslateService);

  readonly rating = input.required<number>();

  /** `small` : cartes et en-tête ; `large` : résumé de la section « Avis ». */
  readonly size = input<'small' | 'large'>('small');

  readonly fills = computed(() => toStarFills(this.rating()));

  readonly label = computed(() => formatRating(this.rating(), this.translate.currentLang()));
}

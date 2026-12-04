import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';

import { formatReviewDate } from '../../../../shared/avis/utils/avis-format';
import { formatRating } from '../../../../shared/utils/format-rating';
import { AgencyReview } from '../../models/agency-reviews.model';
import { reviewInitials, saleKey } from '../../pages/agency-reviews/agency-reviews-view';
import { AgencyReviewStarsComponent } from '../agency-review-stars/agency-review-stars.component';

/**
 * Un avis reçu par l'agence (maquette 336:5035) : auteur, date, note, badge de la vente et commentaire.
 * « Signaler » a le même rendu et le même état que sur la page publique (UC9) : visible mais inactif.
 * La réponse de l'agence (UC23) n'existe pas encore : ni bloc de réponse, ni bouton « Répondre ».
 */
@Component({
  selector: 'app-agency-review-card',
  standalone: true,
  imports: [TranslatePipe, AgencyReviewStarsComponent],
  templateUrl: './agency-review-card.component.html',
  styleUrl: './agency-review-card.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyReviewCardComponent {
  private readonly translate = inject(TranslateService);

  readonly review = input.required<AgencyReview>();

  /** Préfixe des identifiants HTML de la carte, unique grâce à l'identifiant de l'avis. */
  readonly idPrefix = computed(() => `agency-review-${this.review().id}`);
  readonly initials = computed(() => reviewInitials(this.review().authorName));
  readonly date = computed(() => formatReviewDate(this.review().publishedAt, this.translate.currentLang()));
  readonly rating = computed(() => formatRating(this.review().rating, this.translate.currentLang()));
  /** Badge de la vente évaluée ; `null` si l'avis n'est lié à aucune vente. */
  readonly sale = computed(() => {
    const sale = this.review().sale;
    return sale && { labelKey: saleKey(sale), locality: sale.locality };
  });
}

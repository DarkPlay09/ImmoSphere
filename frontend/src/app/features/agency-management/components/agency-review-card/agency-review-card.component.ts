import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';

import { formatReviewDate } from '../../../../shared/avis/utils/avis-format';
import { formatRating } from '../../../../shared/utils/format-rating';
import { AgencyReview } from '../../models/agency-reviews.model';
import {
  agencyReplyInitial,
  formatReplyDate,
  reviewInitials,
  saleKey,
} from '../../pages/agency-reviews/agency-reviews-view';
import { AgencyReviewStarsComponent } from '../agency-review-stars/agency-review-stars.component';

/**
 * Un avis reçu par l'agence (maquette 336:5035 et 336:5096) : auteur, date, note, badge de la vente,
 * commentaire, réponse officielle éventuelle (UC23) et actions (« Répondre à cet avis », « Modifier la réponse »,
 * « Signaler »).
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
  readonly replyRequested = output<AgencyReview>();
  readonly reportRequested = output<AgencyReview>();

  /** Préfixe des identifiants HTML de la carte, unique grâce à l'identifiant de l'avis. */
  readonly idPrefix = computed(() => `agency-review-${this.review().id}`);
  readonly initials = computed(() => reviewInitials(this.review().authorName));
  readonly date = computed(() => formatReviewDate(this.review().publishedAt, this.translate.currentLang()));
  readonly rating = computed(() => formatRating(this.review().rating, this.translate.currentLang()));
  readonly hasReply = computed(() => this.review().reply !== null);
  readonly isReported = computed(() => this.review().reportedByCurrentUser === true);

  /** Badge de la vente évaluée ; `null` si l'avis n'est lié à aucune vente. */
  readonly sale = computed(() => {
    const sale = this.review().sale;
    return sale && { labelKey: saleKey(sale), locality: sale.locality };
  });

  readonly replyInitial = computed(() => agencyReplyInitial(this.review().reply?.authorName ?? ''));
  readonly replyWasEdited = computed(() => this.review().reply?.updatedAt != null);
  readonly replyDate = computed(() => {
    const reply = this.review().reply;
    if (!reply) {
      return '';
    }
    return formatReplyDate(reply.updatedAt ?? reply.publishedAt, this.translate.currentLang());
  });

  requestReport(): void {
    if (!this.isReported()) {
      this.reportRequested.emit(this.review());
    }
  }
}

import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';

import { formatReviewDate } from '../../../../shared/avis/utils/avis-format';
import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { ModalComponent } from '../../../../shared/ui/modal/modal.component';
import { AgencyReviewsService } from '../../data-access/agency-reviews.service';
import {
  AGENCY_REVIEW_REPLY_MAX_LENGTH,
  AgencyReview,
  AgencyReviewReply,
} from '../../models/agency-reviews.model';
import {
  isAlreadyAnsweredError,
  isReviewUnavailableError,
  replyErrorKey,
  reviewInitials,
  saleKey,
} from '../../pages/agency-reviews/agency-reviews-view';
import { AgencyReviewStarsComponent } from '../agency-review-stars/agency-review-stars.component';

/**
 * Fenêtre « Répondre à l'avis » / « Modifier la réponse » (UC23, maquette 336:5363, mobile 392:10014).
 * Réutilise la modale accessible partagée (`app-modal`). Le parent la crée à l'ouverture et la détruit
 * à la fermeture : chaque ouverture repart de la réponse existante ou d'un champ vide.
 */
@Component({
  selector: 'app-agency-review-reply-dialog',
  standalone: true,
  imports: [TranslatePipe, AlertComponent, ModalComponent, AgencyReviewStarsComponent],
  templateUrl: './agency-review-reply-dialog.component.html',
  styleUrl: './agency-review-reply-dialog.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyReviewReplyDialogComponent implements OnInit {
  private readonly api = inject(AgencyReviewsService);
  private readonly translate = inject(TranslateService);
  private readonly destroyRef = inject(DestroyRef);

  readonly review = input.required<AgencyReview>();
  readonly agencyName = input.required<string>();
  readonly managerName = input<string>('');

  readonly closed = output<void>();
  readonly saved = output<{ reply: AgencyReviewReply; mode: 'create' | 'edit' }>();
  readonly unavailable = output<void>();
  readonly conflict = output<void>();

  readonly maxLength = AGENCY_REVIEW_REPLY_MAX_LENGTH;
  readonly text = signal('');
  readonly submitting = signal(false);
  readonly errorKey = signal<string | null>(null);
  readonly reviewUnavailable = signal(false);
  readonly alreadyAnswered = signal(false);

  readonly isEdit = computed(() => this.review().reply !== null);
  readonly titleKey = computed(() =>
    this.isEdit() ? 'agencyManagement.reviews.replyDialog.editTitle' : 'agencyManagement.reviews.replyDialog.title',
  );
  readonly submitLabelKey = computed(() => {
    if (this.submitting()) {
      return this.isEdit()
        ? 'agencyManagement.reviews.replyDialog.updating'
        : 'agencyManagement.reviews.replyDialog.publishing';
    }
    return this.isEdit()
      ? 'agencyManagement.reviews.replyDialog.updateSubmit'
      : 'agencyManagement.reviews.replyDialog.publishSubmit';
  });
  readonly initials = computed(() => reviewInitials(this.review().authorName));
  readonly reviewDate = computed(() => formatReviewDate(this.review().publishedAt, this.translate.currentLang()));
  readonly sale = computed(() => {
    const sale = this.review().sale;
    return sale && { labelKey: saleKey(sale), locality: sale.locality };
  });
  readonly trimmedText = computed(() => this.text().trim());
  readonly charCount = computed(() => this.text().length);
  readonly tooLong = computed(() => this.trimmedText().length > this.maxLength);
  readonly canRetry = computed(
    () => this.errorKey() !== null && !this.reviewUnavailable() && !this.alreadyAnswered(),
  );
  readonly canSubmit = computed(
    () =>
      !this.submitting() &&
      !this.reviewUnavailable() &&
      !this.alreadyAnswered() &&
      this.trimmedText().length > 0 &&
      !this.tooLong(),
  );

  ngOnInit(): void {
    this.text.set(this.review().reply?.text ?? '');
  }

  onTextInput(event: Event): void {
    this.text.set((event.target as HTMLTextAreaElement).value);
    if (this.errorKey() !== null && !this.reviewUnavailable() && !this.alreadyAnswered()) {
      this.errorKey.set(null);
    }
  }

  submit(): void {
    if (!this.canSubmit()) {
      return;
    }

    const mode: 'create' | 'edit' = this.isEdit() ? 'edit' : 'create';
    const trimmed = this.trimmedText();
    this.submitting.set(true);
    this.errorKey.set(null);

    const request$ =
      mode === 'edit'
        ? this.api.updateReply(this.review().id, trimmed)
        : this.api.publishReply(this.review().id, trimmed);

    request$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (reply) => this.saved.emit({ reply, mode }),
      error: (error: unknown) => this.handleError(error),
    });
  }

  close(): void {
    if (!this.submitting()) {
      this.closed.emit();
    }
  }

  private handleError(error: unknown): void {
    this.submitting.set(false);
    this.errorKey.set(replyErrorKey(error));
    if (isReviewUnavailableError(error)) {
      this.reviewUnavailable.set(true);
      this.unavailable.emit();
    } else if (isAlreadyAnsweredError(error)) {
      this.alreadyAnswered.set(true);
      this.conflict.emit();
    }
  }
}

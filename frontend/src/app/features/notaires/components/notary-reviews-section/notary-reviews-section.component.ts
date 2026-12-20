import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  effect,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { TranslatePipe } from '@ngx-translate/core';
import { finalize } from 'rxjs';

import { AuthSessionService } from '../../../auth/data-access/auth-session.service';
import { AvisCardComponent } from '../../../../shared/avis/components/avis-card/avis-card.component';
import { AvisSummaryComponent } from '../../../../shared/avis/components/avis-summary/avis-summary.component';
import { PublicAvisReportHostComponent } from '../../../../shared/avis/components/avis-report-dialog/public-avis-report-host.component';
import type { Avis, AvisSummary } from '../../../../shared/avis/models/avis.model';
import { ActionButtonComponent } from '../../../../shared/ui/action-button/action-button.component';
import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { EmptyStateComponent } from '../../../../shared/ui/empty-state/empty-state.component';
import { NotariesApiService } from '../../data-access/notaries-api.service';

@Component({
  selector: 'app-notary-reviews-section',
  standalone: true,
  imports: [
    TranslatePipe,
    ActionButtonComponent,
    AlertComponent,
    EmptyStateComponent,
    AvisSummaryComponent,
    AvisCardComponent,
    PublicAvisReportHostComponent,
  ],
  templateUrl: './notary-reviews-section.component.html',
  styleUrl: './notary-reviews-section.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotaryReviewsSectionComponent {
  private readonly api = inject(NotariesApiService);
  private readonly session = inject(AuthSessionService);
  private readonly destroyRef = inject(DestroyRef);

  readonly notaryId = input.required<string>();
  readonly reviewSummary = input<AvisSummary | null | undefined>(null);
  readonly reviews = input<readonly Avis[] | undefined>(undefined);
  readonly isOwnProfile = input(false);

  readonly reviewsChanged = output<void>();

  readonly stars = [1, 2, 3, 4, 5] as const;

  readonly canReview = signal(false);
  readonly alreadyReviewed = signal(false);
  readonly formOpen = signal(false);
  readonly rating = signal(5);
  readonly comment = signal('');
  readonly submittingReview = signal(false);
  readonly reviewErrorKey = signal<string | null>(null);
  readonly reviewSuccess = signal(false);

  readonly activeReplyAvisId = signal<number | null>(null);
  readonly replyText = signal('');
  readonly replyIsUpdate = signal(false);
  readonly submittingReply = signal(false);
  readonly replyErrorKey = signal<string | null>(null);

  private readonly locallyReportedIds = signal<ReadonlySet<number>>(new Set());

  readonly displayReviews = computed(() => {
    const items = this.reviews();
    if (!items) {
      return undefined;
    }
    const reported = this.locallyReportedIds();
    return items.map((item) =>
      reported.has(item.id) ? { ...item, reportedByCurrentUser: true } : item,
    );
  });

  constructor() {
    effect(() => {
      const id = this.notaryId();
      const authenticated = this.session.isAuthenticated();
      const own = this.isOwnProfile();

      this.canReview.set(false);
      this.alreadyReviewed.set(false);
      this.formOpen.set(false);

      if (!id || !authenticated || own) {
        return;
      }

      this.api
        .getReviewEligibility(id)
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe({
          next: (res) => {
            this.canReview.set(res.canReview);
            this.alreadyReviewed.set(res.alreadyReviewed);
          },
          error: () => {
            this.canReview.set(false);
          },
        });
    });
  }

  openReviewForm(): void {
    if (!this.canReview()) {
      return;
    }
    this.reviewErrorKey.set(null);
    this.reviewSuccess.set(false);
    this.formOpen.set(true);
  }

  cancelReviewForm(): void {
    this.formOpen.set(false);
    this.reviewErrorKey.set(null);
  }

  onCommentInput(event: Event): void {
    this.comment.set((event.target as HTMLTextAreaElement).value);
    this.reviewErrorKey.set(null);
  }

  submitReview(): void {
    if (this.submittingReview()) {
      return;
    }

    const text = this.comment().trim();
    if (!text) {
      this.reviewErrorKey.set('notaries.detail.reviews.errors.commentRequired');
      return;
    }

    this.submittingReview.set(true);
    this.reviewErrorKey.set(null);

    this.api
      .createNotaryReview(this.notaryId(), this.rating(), text)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.submittingReview.set(false)),
      )
      .subscribe({
        next: () => {
          this.formOpen.set(false);
          this.comment.set('');
          this.canReview.set(false);
          this.alreadyReviewed.set(true);
          this.reviewSuccess.set(true);
          this.reviewsChanged.emit();
        },
        error: (error: HttpErrorResponse) => {
          const code = (error.error as { code?: string } | null)?.code;
          if (code === 'AVIS_ALREADY_EXISTS') {
            this.reviewErrorKey.set('notaries.detail.reviews.errors.alreadyReviewed');
          } else if (code === 'NOTARY_REVIEW_NOT_ELIGIBLE') {
            this.reviewErrorKey.set('notaries.detail.reviews.errors.notEligible');
          } else {
            this.reviewErrorKey.set('notaries.detail.reviews.errors.submitFailed');
          }
        },
      });
  }

  openReplyForm(review: Avis): void {
    this.activeReplyAvisId.set(review.id);
    this.replyText.set(review.reply?.text ?? '');
    this.replyIsUpdate.set(Boolean(review.reply));
    this.replyErrorKey.set(null);
  }

  cancelReplyForm(): void {
    this.activeReplyAvisId.set(null);
    this.replyText.set('');
    this.replyErrorKey.set(null);
  }

  onReplyInput(event: Event): void {
    this.replyText.set((event.target as HTMLTextAreaElement).value);
    this.replyErrorKey.set(null);
  }

  submitReply(avisId: number): void {
    if (this.submittingReply()) {
      return;
    }

    const text = this.replyText().trim();
    if (!text) {
      this.replyErrorKey.set('notaries.detail.reviews.errors.replyRequired');
      return;
    }

    this.submittingReply.set(true);
    this.replyErrorKey.set(null);

    this.api
      .replyToNotaryReview(avisId, text, this.replyIsUpdate())
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.submittingReply.set(false)),
      )
      .subscribe({
        next: () => {
          this.cancelReplyForm();
          this.reviewsChanged.emit();
        },
        error: () => {
          this.replyErrorKey.set('notaries.detail.reviews.errors.replyFailed');
        },
      });
  }

  markReported(avisId: number): void {
    this.locallyReportedIds.update((set) => new Set([...set, avisId]));
  }
}

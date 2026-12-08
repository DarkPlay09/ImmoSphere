import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { Observable } from 'rxjs';

import { AlertComponent } from '../../../ui/alert/alert.component';
import { ModalComponent } from '../../../ui/modal/modal.component';
import {
  AVIS_REPORT_COMMENT_MAX_LENGTH,
  AVIS_REPORT_REASONS,
  AvisReportReason,
  AvisReportRequest,
  AvisReportResponse,
  AvisReportTarget,
} from '../../models/avis-report.model';
import { authorInitials, formatReviewDate } from '../../utils/avis-format';
import {
  isReportAlreadyReportedError,
  isReportOwnReviewError,
  isReportUnavailableError,
  reportErrorKey,
} from '../../utils/avis-report-errors';
import { AvisStarsComponent } from '../avis-stars/avis-stars.component';

/**
 * Fenêtre partagée de signalement d'un avis (US 9.3 côté public et US 23.2 côté agence).
 * Construite dans le style de la fenêtre de réponse de l'UC23 (`app-modal`) en l'absence de cadre Figma dédié.
 * Le parent la crée à l'ouverture et la détruit à la fermeture pour repartir d'un formulaire vierge.
 */
@Component({
  selector: 'app-avis-report-dialog',
  standalone: true,
  imports: [TranslatePipe, AlertComponent, ModalComponent, AvisStarsComponent],
  templateUrl: './avis-report-dialog.component.html',
  styleUrl: './avis-report-dialog.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AvisReportDialogComponent {
  private readonly translate = inject(TranslateService);
  private readonly destroyRef = inject(DestroyRef);

  readonly review = input.required<AvisReportTarget>();
  readonly submitReport = input.required<(request: AvisReportRequest) => Observable<AvisReportResponse>>();

  readonly eyebrowKey = input('reviewReport.eyebrow');
  readonly titleKey = input('reviewReport.title');
  readonly descriptionKey = input('reviewReport.description');
  readonly contextLabel = input<string | null>(null);

  readonly closed = output<void>();
  readonly reported = output<AvisReportResponse>();
  readonly alreadyReported = output<void>();
  readonly unavailable = output<void>();

  readonly reasons = AVIS_REPORT_REASONS;
  readonly maxLength = AVIS_REPORT_COMMENT_MAX_LENGTH;

  readonly selectedReason = signal<AvisReportReason | null>(null);
  readonly comment = signal('');
  readonly attemptedSubmit = signal(false);
  readonly submitting = signal(false);
  readonly errorKey = signal<string | null>(null);
  readonly reviewUnavailable = signal(false);
  readonly reviewAlreadyReported = signal(false);
  readonly ownReview = signal(false);

  readonly initials = computed(() => authorInitials(this.review().authorName));
  readonly reviewDate = computed(() => formatReviewDate(this.review().publishedAt, this.translate.currentLang()));
  readonly trimmedComment = computed(() => this.comment().trim());
  readonly charCount = computed(() => this.comment().length);
  readonly commentTooLong = computed(() => this.trimmedComment().length > this.maxLength);
  readonly reasonMissing = computed(() => this.attemptedSubmit() && this.selectedReason() === null);
  readonly isTerminalError = computed(
    () => this.reviewUnavailable() || this.reviewAlreadyReported() || this.ownReview(),
  );
  readonly canRetry = computed(() => this.errorKey() !== null && !this.isTerminalError());

  selectReason(reason: AvisReportReason): void {
    this.selectedReason.set(reason);
    if (this.errorKey() !== null && !this.isTerminalError()) {
      this.errorKey.set(null);
    }
  }

  onCommentInput(event: Event): void {
    this.comment.set((event.target as HTMLTextAreaElement).value);
    if (this.errorKey() !== null && !this.isTerminalError()) {
      this.errorKey.set(null);
    }
  }

  submit(): void {
    if (this.submitting() || this.isTerminalError()) {
      return;
    }

    this.attemptedSubmit.set(true);
    const motif = this.selectedReason();
    if (motif === null || this.commentTooLong()) {
      return;
    }

    const trimmed = this.trimmedComment();
    const payload: AvisReportRequest = {
      motif,
      commentaire: trimmed.length > 0 ? trimmed : null,
    };

    this.submitting.set(true);
    this.errorKey.set(null);

    this.submitReport()(payload)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (response) => {
          this.submitting.set(false);
          this.reported.emit(response);
        },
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
    this.errorKey.set(reportErrorKey(error));

    if (isReportUnavailableError(error)) {
      this.reviewUnavailable.set(true);
      this.unavailable.emit();
    } else if (isReportAlreadyReportedError(error)) {
      this.reviewAlreadyReported.set(true);
      this.alreadyReported.emit();
    } else if (isReportOwnReviewError(error)) {
      this.ownReview.set(true);
    }
  }
}

import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  inject,
  input,
  OnInit,
  output,
  signal,
} from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { map } from 'rxjs';

import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { AvatarComponent } from '../../../../shared/ui/avatar/avatar.component';
import { ConfirmDialogComponent } from '../../../../shared/ui/confirm-dialog/confirm-dialog.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';
import { ModalComponent } from '../../../../shared/ui/modal/modal.component';
import { AdminModerationApiService } from '../../data-access/admin-moderation-api.service';
import type {
  DeleteReviewResult,
  ModerationDecision,
  ReportedReviewDetail,
} from '../../models/admin-moderation.model';
import { adminFullName, adminInitials } from '../../pages/admin-administrators/admin-administrators-view';
import {
  extractConflictDecision,
  formatDateTime,
  isAlreadyProcessedConflict,
  moderationErrorKey,
  reasonLabelKey,
  starSlots,
} from '../../pages/admin-moderation-view';

/**
 * Modale d'examen et suppression d'un avis signalé (UC 34, US 34.2 et 34.3).
 * Affiche note, commentaire, auteur, profil évalué, signalements et permet la suppression avec motif obligatoire, confirmation et recalcul de la moyenne.
 */
@Component({
  selector: 'app-admin-review-detail-dialog',
  standalone: true,
  imports: [
    TranslatePipe,
    AlertComponent,
    AvatarComponent,
    ConfirmDialogComponent,
    LoadingStateComponent,
    ModalComponent,
  ],
  templateUrl: './admin-review-detail-dialog.component.html',
  styleUrl: './admin-review-detail-dialog.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminReviewDetailDialogComponent implements OnInit {
  readonly avisId = input.required<number>();
  readonly closed = output<void>();
  readonly deleted = output<{ readonly result: DeleteReviewResult; readonly profileName: string }>();

  private readonly api = inject(AdminModerationApiService);
  private readonly translate = inject(TranslateService);
  private readonly destroyRef = inject(DestroyRef);

  readonly loading = signal(true);
  readonly loadErrorKey = signal<string | null>(null);
  readonly detail = signal<ReportedReviewDetail | null>(null);

  readonly reason = signal('');
  readonly submitting = signal(false);
  readonly actionErrorKey = signal<string | null>(null);
  readonly conflictDecision = signal<ModerationDecision | null>(null);
  readonly confirmOpen = signal(false);

  readonly currentLang = toSignal(
    this.translate.onLangChange.pipe(map((event) => event.lang)),
    { initialValue: this.translate.getCurrentLang() || 'fr' },
  );

  readonly authorName = computed(() => {
    const d = this.detail();
    return d ? adminFullName({ prenom: d.auteurPrenom, nom: d.auteurNom }) : '';
  });

  readonly authorInitials = computed(() => {
    const d = this.detail();
    return d ? adminInitials({ prenom: d.auteurPrenom, nom: d.auteurNom }) : '?';
  });

  readonly stars = computed(() => starSlots(this.detail()?.note ?? 0));
  readonly recordedDecision = computed(() => this.conflictDecision() ?? this.detail()?.decision ?? null);
  readonly canDelete = computed(() => {
    const d = this.detail();
    return d !== null && d.statut === 'a_examiner' && this.conflictDecision() === null;
  });

  ngOnInit(): void {
    this.loadDetail();
  }

  requestClose(): void {
    if (this.submitting()) {
      return;
    }
    this.closed.emit();
  }

  onReasonInput(event: Event): void {
    this.reason.set((event.target as HTMLTextAreaElement).value);
    this.actionErrorKey.set(null);
  }

  askDeleteConfirmation(): void {
    if (!this.reason().trim()) {
      this.actionErrorKey.set('admin.moderation.errors.reasonRequired');
      return;
    }
    this.actionErrorKey.set(null);
    this.confirmOpen.set(true);
  }

  confirmDelete(): void {
    const current = this.detail();
    if (!current || this.submitting()) {
      return;
    }

    this.submitting.set(true);
    this.actionErrorKey.set(null);
    this.api
      .deleteReview(current.avisId, this.reason().trim())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (result) => {
          this.submitting.set(false);
          this.confirmOpen.set(false);
          this.deleted.emit({ result, profileName: current.profilEvalueNom });
        },
        error: (error: unknown) => {
          this.submitting.set(false);
          this.confirmOpen.set(false);
          this.actionErrorKey.set(moderationErrorKey(error));
          const decision = extractConflictDecision(error);
          if (decision) {
            this.conflictDecision.set(decision);
          }
          if (isAlreadyProcessedConflict(error)) {
            this.loadDetail();
          }
        },
      });
  }

  dateTime(iso: string | null): string | null {
    return formatDateTime(iso, this.currentLang());
  }

  reasonKey(code: string): string {
    return reasonLabelKey(code);
  }

  loadDetail(): void {
    this.loading.set(true);
    this.loadErrorKey.set(null);
    this.api
      .getReportedReviewDetail(this.avisId())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (detail) => {
          this.detail.set(detail);
          this.loading.set(false);
        },
        error: (error: unknown) => {
          this.loading.set(false);
          this.loadErrorKey.set(moderationErrorKey(error));
        },
      });
  }
}

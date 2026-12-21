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

import { resolveApiImageUrl } from '../../../../shared/properties/mappers/property-search.mapper';
import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { ConfirmDialogComponent } from '../../../../shared/ui/confirm-dialog/confirm-dialog.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';
import { ModalComponent } from '../../../../shared/ui/modal/modal.component';
import { AdminModerationApiService } from '../../data-access/admin-moderation-api.service';
import type { ModerationDecision, ReportedListingDetail } from '../../models/admin-moderation.model';
import {
  extractConflictDecision,
  formatCurrency,
  formatDateTime,
  formatLocation,
  isAlreadyProcessedConflict,
  moderationErrorKey,
  reasonLabelKey,
} from '../../pages/admin-moderation-view';

/**
 * Modale d'examen et retrait d'une annonce signalée (UC 33, US 33.2 et 33.3).
 * Permet de consulter le détail et les signalements, quitter sans supprimer ou retirer avec motif obligatoire et confirmation.
 */
@Component({
  selector: 'app-admin-listing-detail-dialog',
  standalone: true,
  imports: [
    TranslatePipe,
    AlertComponent,
    ConfirmDialogComponent,
    LoadingStateComponent,
    ModalComponent,
  ],
  templateUrl: './admin-listing-detail-dialog.component.html',
  styleUrl: './admin-listing-detail-dialog.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminListingDetailDialogComponent implements OnInit {
  readonly bienId = input.required<number>();
  readonly closed = output<void>();
  readonly removed = output<{ readonly title: string }>();

  private readonly api = inject(AdminModerationApiService);
  private readonly translate = inject(TranslateService);
  private readonly destroyRef = inject(DestroyRef);

  readonly loading = signal(true);
  readonly loadErrorKey = signal<string | null>(null);
  readonly detail = signal<ReportedListingDetail | null>(null);

  readonly reason = signal('');
  readonly submitting = signal(false);
  readonly actionErrorKey = signal<string | null>(null);
  readonly conflictDecision = signal<ModerationDecision | null>(null);
  readonly confirmOpen = signal(false);

  readonly currentLang = toSignal(
    this.translate.onLangChange.pipe(map((event) => event.lang)),
    { initialValue: this.translate.getCurrentLang() || 'fr' },
  );

  readonly listingTitle = computed(() => this.detail()?.titre ?? '');
  readonly resolvedImageUrl = computed(() => resolveApiImageUrl(this.detail()?.imageUrl ?? null));
  readonly locationLabel = computed(() => {
    const d = this.detail();
    return d ? formatLocation(d.localite, d.codePostal) : '';
  });

  readonly formattedPrice = computed(() => {
    const d = this.detail();
    return d ? formatCurrency(d.prix, this.currentLang()) : null;
  });

  readonly recordedDecision = computed(() => this.conflictDecision() ?? this.detail()?.decision ?? null);
  readonly canRemove = computed(() => {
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

  askRemoveConfirmation(): void {
    if (!this.reason().trim()) {
      this.actionErrorKey.set('admin.moderation.errors.reasonRequired');
      return;
    }
    this.actionErrorKey.set(null);
    this.confirmOpen.set(true);
  }

  confirmRemove(): void {
    const current = this.detail();
    if (!current || this.submitting()) {
      return;
    }

    this.submitting.set(true);
    this.actionErrorKey.set(null);
    this.api
      .removeListing(current.bienId, this.reason().trim())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.submitting.set(false);
          this.confirmOpen.set(false);
          this.removed.emit({ title: current.titre });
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
      .getReportedListingDetail(this.bienId())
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

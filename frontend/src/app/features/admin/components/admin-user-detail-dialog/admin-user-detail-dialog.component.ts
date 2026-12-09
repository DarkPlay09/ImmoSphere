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
import type { AdminUserDetail, SuspensionTypeCode } from '../../models/admin-moderation.model';
import { adminFullName, adminInitials } from '../../pages/admin-administrators/admin-administrators-view';
import {
  formatDateTime,
  formatShortDate,
  isAlreadyProcessedConflict,
  isValidSuspensionDuration,
  moderationErrorKey,
  reasonLabelKey,
  SUSPENSION_DEFAULT_DAYS,
  SUSPENSION_MAX_DAYS,
  SUSPENSION_MIN_DAYS,
} from '../../pages/admin-moderation-view';

export interface UserModerationResult {
  readonly noticeKey: string;
  readonly userName: string;
}

type ActionPanel = 'none' | 'warn' | 'suspend';

/**
 * Modale de détail et modération d'un utilisateur (UC 32, US 32.2 à 32.5) :
 * consultation des signalements/historique, avertissement, suspension (temporaire ou définitive) et réactivation.
 */
@Component({
  selector: 'app-admin-user-detail-dialog',
  standalone: true,
  imports: [
    TranslatePipe,
    AlertComponent,
    AvatarComponent,
    ConfirmDialogComponent,
    LoadingStateComponent,
    ModalComponent,
  ],
  templateUrl: './admin-user-detail-dialog.component.html',
  styleUrl: './admin-user-detail-dialog.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminUserDetailDialogComponent implements OnInit {
  readonly userId = input.required<number>();
  readonly closed = output<void>();
  readonly moderated = output<UserModerationResult>();

  private readonly api = inject(AdminModerationApiService);
  private readonly translate = inject(TranslateService);
  private readonly destroyRef = inject(DestroyRef);

  readonly loading = signal(true);
  readonly loadErrorKey = signal<string | null>(null);
  readonly detail = signal<AdminUserDetail | null>(null);

  readonly activePanel = signal<ActionPanel>('none');
  readonly warningMessage = signal('');
  readonly suspensionType = signal<SuspensionTypeCode>('TEMPORAIRE');
  readonly suspensionDays = signal<number>(SUSPENSION_DEFAULT_DAYS);
  readonly suspensionMinDays = SUSPENSION_MIN_DAYS;
  readonly suspensionMaxDays = SUSPENSION_MAX_DAYS;
  readonly suspensionReason = signal('');

  readonly submitting = signal(false);
  readonly actionErrorKey = signal<string | null>(null);
  readonly confirmSuspendOpen = signal(false);
  readonly confirmReactivateOpen = signal(false);

  readonly currentLang = toSignal(
    this.translate.onLangChange.pipe(map((event) => event.lang)),
    { initialValue: this.translate.getCurrentLang() || 'fr' },
  );

  readonly fullName = computed(() => {
    const u = this.detail();
    return u ? adminFullName(u) : '';
  });

  readonly initials = computed(() => {
    const u = this.detail();
    return u ? adminInitials(u) : '?';
  });

  readonly isSuspended = computed(() => {
    const u = this.detail();
    return u !== null && u.statutCompte !== 'actif';
  });

  readonly confirmParams = computed(() => ({
    name: this.fullName(),
  }));

  ngOnInit(): void {
    this.loadDetail();
  }

  requestClose(): void {
    if (this.submitting()) {
      return;
    }
    this.closed.emit();
  }

  togglePanel(panel: ActionPanel): void {
    this.actionErrorKey.set(null);
    this.activePanel.update((current) => (current === panel ? 'none' : panel));
  }

  onWarningInput(event: Event): void {
    this.warningMessage.set((event.target as HTMLTextAreaElement).value);
    this.actionErrorKey.set(null);
  }

  onSuspensionTypeChange(type: SuspensionTypeCode): void {
    this.suspensionType.set(type);
    this.actionErrorKey.set(null);
  }

  onSuspensionDaysInput(event: Event): void {
    const raw = Number((event.target as HTMLInputElement).value);
    this.suspensionDays.set(Number.isFinite(raw) ? raw : 0);
    this.actionErrorKey.set(null);
  }

  onSuspensionReasonInput(event: Event): void {
    this.suspensionReason.set((event.target as HTMLTextAreaElement).value);
    this.actionErrorKey.set(null);
  }

  submitWarning(): void {
    const user = this.detail();
    const message = this.warningMessage().trim();
    if (!user || this.submitting()) {
      return;
    }
    if (!message) {
      this.actionErrorKey.set('admin.moderation.errors.warningRequired');
      return;
    }

    this.submitting.set(true);
    this.actionErrorKey.set(null);
    this.api
      .warnUser(user.id, message)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.submitting.set(false);
          this.warningMessage.set('');
          this.activePanel.set('none');
          this.moderated.emit({
            noticeKey: 'admin.users.notices.warned',
            userName: adminFullName(user),
          });
          this.loadDetail();
        },
        error: (error: unknown) => {
          this.submitting.set(false);
          this.actionErrorKey.set(moderationErrorKey(error));
        },
      });
  }

  askSuspendConfirmation(): void {
    const reason = this.suspensionReason().trim();
    if (!reason) {
      this.actionErrorKey.set('admin.moderation.errors.reasonRequired');
      return;
    }
    if (!isValidSuspensionDuration(this.suspensionType(), this.suspensionDays())) {
      this.actionErrorKey.set('admin.moderation.errors.invalidSuspensionDuration');
      return;
    }
    this.actionErrorKey.set(null);
    this.confirmSuspendOpen.set(true);
  }

  confirmSuspend(): void {
    const user = this.detail();
    if (!user || this.submitting()) {
      return;
    }

    this.submitting.set(true);
    this.actionErrorKey.set(null);
    const type = this.suspensionType();
    this.api
      .suspendUser(user.id, {
        type,
        dureeJours: type === 'TEMPORAIRE' ? this.suspensionDays() : null,
        motif: this.suspensionReason().trim(),
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.submitting.set(false);
          this.confirmSuspendOpen.set(false);
          this.suspensionReason.set('');
          this.activePanel.set('none');
          this.moderated.emit({
            noticeKey: 'admin.users.notices.suspended',
            userName: adminFullName(user),
          });
          this.loadDetail();
        },
        error: (error: unknown) => {
          this.submitting.set(false);
          this.confirmSuspendOpen.set(false);
          this.actionErrorKey.set(moderationErrorKey(error));
          if (isAlreadyProcessedConflict(error)) {
            this.loadDetail();
          }
        },
      });
  }

  askReactivateConfirmation(): void {
    this.actionErrorKey.set(null);
    this.confirmReactivateOpen.set(true);
  }

  confirmReactivate(): void {
    const user = this.detail();
    if (!user || this.submitting()) {
      return;
    }

    this.submitting.set(true);
    this.actionErrorKey.set(null);
    this.api
      .reactivateUser(user.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.submitting.set(false);
          this.confirmReactivateOpen.set(false);
          this.moderated.emit({
            noticeKey: 'admin.users.notices.reactivated',
            userName: adminFullName(user),
          });
          this.loadDetail();
        },
        error: (error: unknown) => {
          this.submitting.set(false);
          this.confirmReactivateOpen.set(false);
          this.actionErrorKey.set(moderationErrorKey(error));
          if (isAlreadyProcessedConflict(error)) {
            this.loadDetail();
          }
        },
      });
  }

  shortDate(iso: string | null): string | null {
    return formatShortDate(iso, this.currentLang());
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
      .getUserDetail(this.userId())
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

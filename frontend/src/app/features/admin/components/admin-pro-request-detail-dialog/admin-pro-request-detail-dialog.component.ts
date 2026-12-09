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
import { Observable, map } from 'rxjs';

import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { ConfirmDialogComponent } from '../../../../shared/ui/confirm-dialog/confirm-dialog.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';
import { ModalComponent } from '../../../../shared/ui/modal/modal.component';
import { AdminContentApiService } from '../../data-access/admin-content-api.service';
import type {
  ProRequestDecision,
  ProRequestDetail,
  ProRequestStatus,
  ProRequestType,
  SupportingDocument,
} from '../../models/admin-content.model';
import {
  adminContentErrorKey,
  extractProRequestDecision,
  fileSizeInKilobytes,
  proRequestDisplayReference,
  requesterFullName,
} from '../../pages/admin-content-view';
import { formatDateTime, formatLocation } from '../../pages/admin-moderation-view';

/** Délai avant de libérer l'URL temporaire d'un justificatif, le temps que le navigateur lance le téléchargement. */
const OBJECT_URL_REVOKE_DELAY_MS = 1000;

type PendingAction = 'accept' | 'reject';

/** Textes de la confirmation selon l'action choisie : le refus est présenté comme une action destructive. */
const CONFIRM_DIALOGS = {
  accept: { variant: 'primary', prefix: 'admin.proRequests.acceptDialog' },
  reject: { variant: 'danger', prefix: 'admin.proRequests.rejectDialog' },
} as const;

/**
 * Modale d'examen d'une demande professionnelle (UC 39, US 39.2 à 39.4) :
 * informations du demandeur, justificatifs, acceptation ou refus motivé avec confirmation.
 */
@Component({
  selector: 'app-admin-pro-request-detail-dialog',
  standalone: true,
  imports: [TranslatePipe, AlertComponent, ConfirmDialogComponent, LoadingStateComponent, ModalComponent],
  templateUrl: './admin-pro-request-detail-dialog.component.html',
  styleUrl: './admin-pro-request-detail-dialog.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminProRequestDetailDialogComponent implements OnInit {
  readonly type = input.required<ProRequestType>();
  readonly reference = input.required<string>();
  readonly closed = output<void>();
  readonly decided = output<ProRequestStatus>();
  readonly refreshed = output<void>();

  private readonly api = inject(AdminContentApiService);
  private readonly translate = inject(TranslateService);
  private readonly destroyRef = inject(DestroyRef);

  readonly loading = signal(true);
  readonly loadErrorKey = signal<string | null>(null);
  readonly detail = signal<ProRequestDetail | null>(null);
  readonly reason = signal('');
  readonly submitting = signal(false);
  readonly actionErrorKey = signal<string | null>(null);
  readonly conflictDecision = signal<ProRequestDecision | null>(null);
  readonly pendingAction = signal<PendingAction | null>(null);

  readonly currentLang = toSignal(this.translate.onLangChange.pipe(map((event) => event.lang)), {
    initialValue: this.translate.getCurrentLang() || 'fr',
  });

  readonly displayReference = computed(() =>
    proRequestDisplayReference({ type: this.type(), reference: this.reference() }),
  );
  readonly confirmDialog = computed(() => CONFIRM_DIALOGS[this.pendingAction() ?? 'accept']);
  readonly recordedDecision = computed(() => this.conflictDecision() ?? this.detail()?.decision ?? null);
  readonly canDecide = computed(() => {
    const current = this.detail();
    return current !== null && current.demande.statut === 'en_attente' && this.conflictDecision() === null;
  });

  ngOnInit(): void {
    this.loadDetail();
  }

  requestClose(): void {
    if (!this.submitting()) {
      this.closed.emit();
    }
  }

  onReasonInput(event: Event): void {
    this.reason.set((event.target as HTMLTextAreaElement).value);
    this.actionErrorKey.set(null);
  }

  askAccept(): void {
    this.actionErrorKey.set(null);
    this.pendingAction.set('accept');
  }

  askReject(): void {
    if (!this.reason().trim()) {
      this.actionErrorKey.set('admin.proRequests.errors.reasonRequired');
      return;
    }
    this.actionErrorKey.set(null);
    this.pendingAction.set('reject');
  }

  confirmDecision(): void {
    const action = this.pendingAction();
    if (!action || this.submitting()) {
      return;
    }
    this.submitting.set(true);
    this.decisionRequest(action)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (decision) => {
          this.submitting.set(false);
          this.pendingAction.set(null);
          this.decided.emit(decision.statut);
        },
        error: (error: unknown) => {
          this.submitting.set(false);
          this.pendingAction.set(null);
          this.actionErrorKey.set(adminContentErrorKey(error));
          const recorded = extractProRequestDecision(error);
          this.conflictDecision.set(recorded);
          if (recorded) {
            this.refreshed.emit();
          }
        },
      });
  }

  openDocument(document: SupportingDocument): void {
    this.actionErrorKey.set(null);
    this.api
      .getSupportingDocument(this.type(), this.reference(), document.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (blob) => downloadBlob(blob, document.nomFichier),
        error: (error: unknown) => this.actionErrorKey.set(adminContentErrorKey(error)),
      });
  }

  fullName(current: ProRequestDetail): string {
    return requesterFullName(current.demande);
  }

  location(current: ProRequestDetail): string {
    return formatLocation(current.demande.localite, current.demande.codePostal);
  }

  sizeInKb(document: SupportingDocument): number {
    return fileSizeInKilobytes(document.taille);
  }

  dateTime(iso: string | null): string | null {
    return formatDateTime(iso, this.currentLang());
  }

  loadDetail(): void {
    this.loading.set(true);
    this.loadErrorKey.set(null);
    this.api
      .getProRequest(this.type(), this.reference())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (detail) => {
          this.detail.set(detail);
          this.loading.set(false);
        },
        error: (error: unknown) => {
          this.loading.set(false);
          this.loadErrorKey.set(adminContentErrorKey(error));
        },
      });
  }

  private decisionRequest(action: PendingAction): Observable<ProRequestDecision> {
    return action === 'accept'
      ? this.api.acceptProRequest(this.type(), this.reference())
      : this.api.rejectProRequest(this.type(), this.reference(), this.reason().trim());
  }
}

/** Télécharge un fichier reçu en blob via une URL temporaire, sans jamais exposer d'URL publique. */
function downloadBlob(blob: Blob, fileName: string): void {
  const url = URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = url;
  link.download = fileName;
  link.rel = 'noopener';
  link.click();
  setTimeout(() => URL.revokeObjectURL(url), OBJECT_URL_REVOKE_DELAY_MS);
}

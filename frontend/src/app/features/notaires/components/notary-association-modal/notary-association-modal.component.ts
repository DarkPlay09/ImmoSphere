import { CurrencyPipe, DecimalPipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  input,
  linkedSignal,
  output,
  signal,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

import { ModalComponent } from '../../../../shared/ui/modal/modal.component';
import { AvatarComponent } from '../../../../shared/ui/avatar/avatar.component';
import { ActionButtonComponent } from '../../../../shared/ui/action-button/action-button.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';
import { EmptyStateComponent } from '../../../../shared/ui/empty-state/empty-state.component';
import { AlertComponent } from '../../../../shared/ui/alert/alert.component';

import type {
  AuthenticatedUser,
  AuthSessionStatus,
} from '../../../auth/data-access/auth-session.service';

import type { NotaryDetail } from '../../models/notary-detail.model';

import {
  NOTARY_ASSOCIATION_MAX_MESSAGE_LENGTH,
  NotaryChangeContext,
} from '../../models/notary-association.model';

import type {
  NotaryEligibleFile,
  NotaryEligibleFilesState,
  NotaryAssociationSelection,
  NotaryAssociationRequest,
  NotaryAssociationSubmissionState,
} from '../../models/notary-association.model';

@Component({
  selector: 'app-notary-association-modal',
  standalone: true,
  imports: [
    CurrencyPipe,
    DecimalPipe,
    RouterLink,
    TranslatePipe,
    ModalComponent,
    AvatarComponent,
    ActionButtonComponent,
    LoadingStateComponent,
    EmptyStateComponent,
    AlertComponent,
  ],
  templateUrl: './notary-association-modal.component.html',
  styleUrl: './notary-association-modal.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotaryAssociationModalComponent {
  readonly notary = input.required<NotaryDetail>();

  readonly filesState = input.required<NotaryEligibleFilesState>();

  readonly sessionStatus = input.required<AuthSessionStatus>();

  readonly contact = input<AuthenticatedUser | null>(null);

  readonly changeContext = input<NotaryChangeContext | null>(null);

  readonly createFileEnabled = input(false);

  readonly submissionEnabled = input(false);

  readonly submissionState = input<NotaryAssociationSubmissionState>('idle');

  readonly closeRequested = output<void>();

  readonly retryRequested = output<void>();

  readonly createFileRequested = output<void>();

  readonly selectionConfirmed = output<NotaryAssociationSelection>();

  readonly submissionRequested = output<NotaryAssociationRequest>();

  readonly selectedFileId = signal<string | null>(null);

  readonly step = signal<'selection' | 'verification'>('selection');

  readonly message = signal('');

  readonly maxMessageLength = NOTARY_ASSOCIATION_MAX_MESSAGE_LENGTH;

  readonly failedImages = signal<ReadonlySet<string>>(new Set<string>());

  readonly authenticated = computed(() => this.sessionStatus() === 'authenticated');

  readonly files = computed(() => {
    const state = this.filesState();

    return this.authenticated() && state.status === 'success' ? state.items : [];
  });

  readonly selectedFile = computed(
    () => this.files().find((file) => file.id === this.selectedFileId()) ?? null,
  );

  readonly isVerification = computed(
    () => this.step() === 'verification' && this.selectedFile() !== null,
  );

  readonly submitting = computed(() => this.submissionState() === 'submitting');

  readonly uncertain = computed(() => this.submissionState() === 'uncertain');

  readonly locked = computed(() => this.submitting() || this.uncertain());

  readonly confirmed = linkedSignal(() => {
    this.selectedFile();
    this.contact();
    this.message();
    this.step();
    this.changeContext();

    return false;
  });

  readonly canContinue = computed(
    () =>
      this.authenticated() &&
      this.filesState().status === 'success' &&
      this.selectedFile() !== null &&
      !this.locked(),
  );

  readonly contactName = computed(() => {
    const contact = this.contact();

    return [contact?.givenName, contact?.name].filter(Boolean).join(' ');
  });

  readonly canSubmit = computed(
    () =>
      this.isVerification() &&
      this.authenticated() &&
      this.contact() !== null &&
      Boolean(this.contact()?.email?.trim()) &&
      this.confirmed() &&
      this.message().length <= this.maxMessageLength &&
      this.submissionEnabled() &&
      !this.locked(),
  );

  readonly notarySubtitle = computed(() => {
    const notary = this.notary();

    return [notary.officeName, notary.city || notary.province].filter(Boolean).join(' · ');
  });

  readonly rating = computed(() => {
    const notary = this.notary();

    const rating = notary.reviewSummary?.averageRating ?? notary.rating;

    return typeof rating === 'number' && Number.isFinite(rating) && rating >= 0 && rating <= 5
      ? rating
      : null;
  });

  selectFile(fileId: string): void {
    if (
      this.locked() ||
      !this.authenticated() ||
      !this.files().some((file) => file.id === fileId)
    ) {
      return;
    }

    this.selectedFileId.set(fileId);
    this.confirmed.set(false);
  }

  continue(): void {
    const file = this.selectedFile();

    if (!this.canContinue() || !file) {
      return;
    }

    this.confirmed.set(false);
    this.step.set('verification');

    this.selectionConfirmed.emit({
      notaryId: this.notary().id,
      fileId: file.id,
    });
  }

  back(): void {
    if (this.locked()) {
      return;
    }

    this.confirmed.set(false);
    this.step.set('selection');
  }

  updateMessage(value: string): void {
    if (this.locked()) {
      return;
    }

    this.message.set(value);
    this.confirmed.set(false);
  }

  updateConfirmation(value: boolean): void {
    if (!this.locked()) {
      this.confirmed.set(value);
    }
  }

  submit(): void {
    const file = this.selectedFile();

    if (!this.canSubmit() || !file) {
      return;
    }

    this.submissionRequested.emit({
      notaryId: this.notary().id,
      fileId: file.id,
      message: this.message().trim() || null,
    });
  }

  close(): void {
    if (!this.submitting()) {
      this.closeRequested.emit();
    }
  }

  retry(): void {
    if (this.locked()) {
      return;
    }

    this.selectedFileId.set(null);
    this.confirmed.set(false);
    this.step.set('selection');

    this.retryRequested.emit();
  }

  createFile(): void {
    if (this.authenticated() && this.createFileEnabled() && !this.locked()) {
      this.createFileRequested.emit();
    }
  }

  markImageFailed(url: string | null): void {
    if (!url) {
      return;
    }

    this.failedImages.update((images) => new Set([...images, url]));
  }

  imageAvailable(file: NotaryEligibleFile): boolean {
    return Boolean(file.imageUrl && !this.failedImages().has(file.imageUrl));
  }
}

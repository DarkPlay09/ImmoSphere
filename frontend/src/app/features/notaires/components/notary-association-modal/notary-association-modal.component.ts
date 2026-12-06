import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, output, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

import { ModalComponent } from '../../../../shared/ui/modal/modal.component';
import { AvatarComponent } from '../../../../shared/ui/avatar/avatar.component';
import { ActionButtonComponent } from '../../../../shared/ui/action-button/action-button.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';
import { EmptyStateComponent } from '../../../../shared/ui/empty-state/empty-state.component';
import { AlertComponent } from '../../../../shared/ui/alert/alert.component';

import type { AuthSessionStatus } from '../../../auth/data-access/auth-session.service';

import type { NotaryDetail } from '../../models/notary-detail.model';

import type {
  NotaryEligibleFile,
  NotaryEligibleFilesState,
  NotaryAssociationSelection,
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

  readonly createFileEnabled = input(false);

  readonly closeRequested = output<void>();

  readonly retryRequested = output<void>();

  readonly createFileRequested = output<void>();

  readonly selectionConfirmed = output<NotaryAssociationSelection>();

  readonly selectedFileId = signal<string | null>(null);

  readonly step = signal<'selection' | 'verification'>('selection');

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

  readonly canContinue = computed(
    () =>
      this.authenticated() &&
      this.filesState().status === 'success' &&
      this.selectedFile() !== null,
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
    if (!this.authenticated() || !this.files().some((file) => file.id === fileId)) {
      return;
    }

    this.selectedFileId.set(fileId);
  }

  continue(): void {
    const file = this.selectedFile();

    if (!this.canContinue() || !file) {
      return;
    }

    this.step.set('verification');

    this.selectionConfirmed.emit({
      notaryId: this.notary().id,
      fileId: file.id,
    });
  }

  back(): void {
    this.step.set('selection');
  }

  retry(): void {
    this.selectedFileId.set(null);
    this.step.set('selection');
    this.retryRequested.emit();
  }

  createFile(): void {
    if (this.authenticated() && this.createFileEnabled()) {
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

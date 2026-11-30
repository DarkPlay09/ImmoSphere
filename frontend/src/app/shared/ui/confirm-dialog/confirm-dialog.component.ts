import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';

import { ModalComponent } from '../modal/modal.component';
import { ActionButtonComponent } from '../action-button/action-button.component';

export type ConfirmDialogVariant = 'primary' | 'danger';

@Component({
  selector: 'app-confirm-dialog',
  standalone: true,
  imports: [ModalComponent, ActionButtonComponent],
  templateUrl: './confirm-dialog.component.html',
  styleUrl: './confirm-dialog.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ConfirmDialogComponent {
  readonly open = input(false);

  readonly titleKey = input.required<string>();
  readonly descriptionKey = input<string | null>(null);

  readonly titleParams = input<Record<string, string | number>>({});

  readonly descriptionParams = input<Record<string, string | number>>({});

  readonly confirmLabelKey = input('ui.confirmDialog.confirm');
  readonly cancelLabelKey = input('ui.confirmDialog.cancel');
  readonly loadingLabelKey = input('ui.confirmDialog.loading');

  readonly variant = input<ConfirmDialogVariant>('primary');
  readonly loading = input(false);
  readonly confirmDisabled = input(false);
  readonly showIcon = input(true);
  readonly showClose = input(true);
  readonly closeOnEscape = input(true);

  readonly confirmed = output<void>();
  readonly cancelled = output<void>();

  confirm(): void {
    if (!this.open() || this.loading() || this.confirmDisabled()) {
      return;
    }

    this.confirmed.emit();
  }

  cancel(): void {
    if (!this.open() || this.loading()) {
      return;
    }

    this.cancelled.emit();
  }
}

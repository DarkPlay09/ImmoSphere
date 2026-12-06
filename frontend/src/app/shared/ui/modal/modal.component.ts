import {
  afterRenderEffect,
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  input,
  output,
  viewChild,
} from '@angular/core';

import { TranslatePipe } from '@ngx-translate/core';
import type { ModalCloseReason, ModalPosition, ModalSize } from './modal.model';

let nextModalId = 0;

@Component({
  selector: 'app-modal',
  standalone: true,
  imports: [TranslatePipe],
  templateUrl: './modal.component.html',
  styleUrl: './modal.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ModalComponent {
  readonly open = input(false);

  readonly titleKey = input.required<string>();
  readonly descriptionKey = input<string | null>(null);

  readonly titleParams = input<Record<string, string | number>>({});

  readonly descriptionParams = input<Record<string, string | number>>({});

  readonly size = input<ModalSize>('md');
  readonly fullscreenOnMobile = input(false);
  readonly showClose = input(true);

  readonly closeOnBackdrop = input(true);
  readonly closeOnEscape = input(true);
  readonly closeDisabled = input(false);

  readonly closeRequested = output<ModalCloseReason>();

  private readonly modalId = ++nextModalId;

  readonly titleId = `ui-modal-title-${this.modalId}`;
  readonly descriptionId = `ui-modal-description-${this.modalId}`;

  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');

  private pointerStartedOnBackdrop = false;

  constructor() {
    afterRenderEffect(() => {
      const element = this.dialog().nativeElement;
      const shouldOpen = this.open();

      if (typeof element.showModal !== 'function') {
        return;
      }

      if (shouldOpen && !element.open) {
        element.showModal();
        this.focusInitialElement(element);
      } else if (!shouldOpen && element.open) {
        element.close();
      }
    });
  }

  requestClose(reason: ModalCloseReason): void {
    if (!this.open() || this.closeDisabled()) {
      return;
    }

    this.closeRequested.emit(reason);
  }

  onCancel(event: Event): void {
    event.preventDefault();

    if (this.closeOnEscape()) {
      this.requestClose('escape');
    }
  }

  onNativeClose(): void {
    if (this.open() && !this.dialog().nativeElement.open) {
      this.closeRequested.emit('native');
    }
  }

  onPointerDown(event: Event): void {
    this.pointerStartedOnBackdrop = event.target === this.dialog().nativeElement;
  }

  onBackdropClick(event: Event): void {
    const startedOnBackdrop = this.pointerStartedOnBackdrop;

    this.pointerStartedOnBackdrop = false;

    if (
      startedOnBackdrop &&
      event.target === this.dialog().nativeElement &&
      this.closeOnBackdrop()
    ) {
      this.requestClose('backdrop');
    }
  }

  get panelPosition(): ModalPosition {
    return 'center';
  }

  private focusInitialElement(dialog: HTMLDialogElement): void {
    const marker = dialog.querySelector<HTMLElement>(
      '[data-modal-initial-focus], [data-drawer-initial-focus]',
    );

    if (!marker) {
      return;
    }

    const selector = [
      'button:not(:disabled)',
      'input:not(:disabled):not([type="hidden"])',
      'textarea:not(:disabled)',
      'select:not(:disabled)',
      'a[href]',
      '[tabindex="0"]',
    ].join(',');

    const target = marker.matches(selector) ? marker : marker.querySelector<HTMLElement>(selector);

    target?.focus({ preventScroll: true });
  }
}

import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  inject,
  input,
  output,
  signal,
} from '@angular/core';

import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

@Component({
  selector: 'app-account-menu',
  standalone: true,
  imports: [RouterLink, TranslatePipe],
  templateUrl: './account-menu.component.html',
  styleUrl: './account-menu.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '(document:click)': 'onDocumentClick($event)',
    '(focusout)': 'onFocusOut($event)',
  },
})
export class AccountMenuComponent {
  private readonly element = inject(ElementRef<HTMLElement>);

  readonly email = input<string>('');
  readonly displayName = input<string | null>(null);
  readonly accountRoute = input<string | null>(null);

  readonly isLoggingOut = input(false);
  readonly logoutFailed = input(false);

  readonly logoutRequested = output<void>();

  readonly isOpen = signal(false);

  toggle(): void {
    this.isOpen.update((open) => !open);
  }

  close(): void {
    this.isOpen.set(false);
  }

  requestLogout(): void {
    if (this.isLoggingOut()) {
      return;
    }

    this.logoutRequested.emit();
  }

  onDocumentClick(event: MouseEvent): void {
    if (event.target instanceof Node && !this.element.nativeElement.contains(event.target)) {
      this.close();
    }
  }

  onFocusOut(event: FocusEvent): void {
    const next = event.relatedTarget;

    if (!(next instanceof Node) || !this.element.nativeElement.contains(next)) {
      this.close();
    }
  }

  closeOnEscape(event: Event, trigger: HTMLButtonElement): void {
    if (!this.isOpen()) {
      return;
    }

    event.preventDefault();
    event.stopPropagation();

    trigger.focus();
    this.close();
  }
}

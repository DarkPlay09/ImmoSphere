import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  ElementRef,
  inject,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { filter } from 'rxjs';

import type { AuthenticatedUser } from '../../../../features/auth/data-access/auth-session.service';
import { resolveApiImageUrl } from '../../../properties/mappers/property-search.mapper';
import { AvatarComponent } from '../../../ui/avatar/avatar.component';
import { resolveUserMenuLinks } from '../../utils/user-menu-navigation';

@Component({
  selector: 'app-account-menu',
  standalone: true,
  imports: [RouterLink, TranslatePipe, AvatarComponent],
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
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  private readonly triggerButton = viewChild<ElementRef<HTMLButtonElement>>('trigger');
  private readonly menuPanel = viewChild<ElementRef<HTMLElement>>('panel');

  readonly user = input<AuthenticatedUser | null>(null);
  readonly email = input<string>('');
  readonly displayName = input<string | null>(null);
  readonly photoUrl = input<string | null>(null);
  readonly roleKey = input<string | null>(null);
  readonly variant = input<'navbar' | 'management'>('navbar');
  readonly showLogout = input(true);

  readonly isLoggingOut = input(false);
  readonly logoutFailed = input(false);

  readonly logoutRequested = output<void>();

  readonly isOpen = signal(false);
  private readonly currentUrl = signal(this.router.url);

  readonly effectiveName = computed(() => {
    const explicit = this.displayName()?.trim();
    if (explicit) {
      return explicit;
    }
    const u = this.user();
    const joined = [u?.givenName, u?.name]
      .map((part) => part?.trim())
      .filter(Boolean)
      .join(' ');
    return joined || this.effectiveEmail();
  });

  readonly effectiveEmail = computed(() => this.email().trim() || this.user()?.email?.trim() || '');

  readonly resolvedPhotoUrl = computed(() =>
    resolveApiImageUrl(this.photoUrl() ?? this.user()?.photoUrl ?? null),
  );

  readonly menuLinks = computed(() => resolveUserMenuLinks(this.user(), this.currentUrl()));

  constructor() {
    this.router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((event) => {
        this.currentUrl.set(event.urlAfterRedirects);
        this.close();
      });
  }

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

  onTriggerKeydown(event: KeyboardEvent): void {
    if (event.key !== 'ArrowDown' && event.key !== 'ArrowUp') {
      return;
    }

    event.preventDefault();
    if (!this.isOpen()) {
      this.isOpen.set(true);
    }
    const targetIndex = event.key === 'ArrowUp' ? -1 : 0;
    queueMicrotask(() => this.focusMenuItem(targetIndex));
  }

  onMenuKeydown(event: KeyboardEvent): void {
    if (!this.isOpen()) {
      return;
    }

    if (event.key === 'Escape') {
      event.preventDefault();
      event.stopPropagation();
      this.close();
      this.triggerButton()?.nativeElement.focus();
      return;
    }

    const items = this.getMenuItems();
    if (items.length === 0) {
      return;
    }

    const active = document.activeElement;
    const currentIndex = items.findIndex((item) => item === active);

    if (event.key === 'ArrowDown') {
      event.preventDefault();
      const nextIndex = currentIndex < 0 ? 0 : (currentIndex + 1) % items.length;
      items[nextIndex].focus();
    } else if (event.key === 'ArrowUp') {
      event.preventDefault();
      const prevIndex = currentIndex <= 0 ? items.length - 1 : currentIndex - 1;
      items[prevIndex].focus();
    } else if (event.key === 'Home') {
      event.preventDefault();
      items[0].focus();
    } else if (event.key === 'End') {
      event.preventDefault();
      items[items.length - 1].focus();
    }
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

  private getMenuItems(): HTMLElement[] {
    const panel = this.menuPanel()?.nativeElement;
    if (!panel) {
      return [];
    }
    return Array.from(panel.querySelectorAll<HTMLElement>('[role="menuitem"]'));
  }

  private focusMenuItem(index: number): void {
    const items = this.getMenuItems();
    if (items.length === 0) {
      return;
    }
    const resolved = index < 0 ? items.length - 1 : Math.min(index, items.length - 1);
    items[resolved].focus();
  }
}

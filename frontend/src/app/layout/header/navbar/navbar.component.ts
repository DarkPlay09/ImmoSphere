import { Component, ElementRef, inject, input, output, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, NavigationEnd } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { TranslatePipe } from '@ngx-translate/core';
import { finalize } from 'rxjs';

import { LanguagePickerComponent } from '../../LanguagePicker/language-picker.component';
import { AuthSessionService } from '../../../features/auth/data-access/auth-session.service';
import { NAVBAR_LINKS } from './data/navbar-links.data';

import { AccountMenuComponent } from '../../../shared/auth/components/account-menu/account-menu.component';

@Component({
  selector: 'app-navbar',
  standalone: true,
  imports: [
    RouterLink,
    RouterLinkActive,
    TranslatePipe,
    LanguagePickerComponent,
    AccountMenuComponent,
  ],
  templateUrl: './navbar.component.html',
  styleUrl: './navbar.component.scss',
  host: {
    '(document:click)': 'onDocumentClick($event)',
  },
})
export class NavbarComponent {
  private readonly router = inject(Router);

  private readonly element = inject(ElementRef<HTMLElement>);

  readonly isMobileMenuOpen = signal(false);

  readonly session = inject(AuthSessionService);

  readonly isLoggedIn = this.session.isAuthenticated;
  readonly isLoggingOut = signal(false);
  readonly logoutFailed = signal(false);

  readonly publishRequested = output<void>();
  readonly favoritesCount = input(0);
  readonly navigationLinks = NAVBAR_LINKS;

  constructor() {
    this.router.events.pipe(takeUntilDestroyed()).subscribe((event) => {
      if (event instanceof NavigationEnd) {
        this.closeMobileMenu();
      }
    });
  }

  toggleMobileMenu(): void {
    this.isMobileMenuOpen.update((open) => !open);
  }

  closeMobileMenu(): void {
    this.isMobileMenuOpen.set(false);
  }

  closeMobileMenuOnEscape(event: Event, trigger: HTMLButtonElement): void {
    if (!this.isMobileMenuOpen() || trigger.getClientRects().length === 0) {
      return;
    }

    event.preventDefault();
    event.stopPropagation();

    this.closeMobileMenu();
    trigger.focus();
  }

  onDocumentClick(event: MouseEvent): void {
    if (!this.isMobileMenuOpen()) {
      return;
    }

    if (event.target instanceof Node && !this.element.nativeElement.contains(event.target)) {
      this.closeMobileMenu();
    }
  }

  goToLogin(): void {
    void this.router.navigate(['/login']);
  }

  retrySession(): void {
    this.session.refresh();
  }

  logout(): void {
    if (this.isLoggingOut() || !this.isLoggedIn()) {
      return;
    }

    this.logoutFailed.set(false);
    this.isLoggingOut.set(true);

    this.session
      .logout()
      .pipe(
        finalize(() => {
          this.isLoggingOut.set(false);
        }),
      )
      .subscribe({
        next: () => {
          this.closeMobileMenu();
        },
        error: () => {
          this.logoutFailed.set(true);
        },
      });
  }
}

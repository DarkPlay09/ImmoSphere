import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  OnInit,
  signal,
} from '@angular/core';

import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router, RouterLink, RouterOutlet } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { finalize } from 'rxjs';

import { AuthSessionService } from '../../features/auth/data-access/auth-session.service';

import { ManagementLayoutComponent } from '../management/management-layout/management-layout.component';
import { ManagementHeaderComponent } from '../management/management-header/management-header.component';
import { ManagementSidebarComponent } from '../management/management-sidebar/management-sidebar.component';
import { ManagementFooterComponent } from '../management/management-footer/management-footer.component';

import { ActionButtonComponent } from '../../shared/ui/action-button/action-button.component';
import { AlertComponent } from '../../shared/ui/alert/alert.component';
import { LoadingStateComponent } from '../../shared/ui/loading-state/loading-state.component';

import { PropertyFavoritesStore } from '../../shared/properties/data-access/property-favorites.store';

import type {
  ManagementSidebarProfile,
  ManagementSidebarSection,
} from '../management/models/management-sidebar.model';

@Component({
  selector: 'app-account-layout',
  standalone: true,
  imports: [
    RouterOutlet,
    RouterLink,
    TranslatePipe,
    ManagementLayoutComponent,
    ManagementHeaderComponent,
    ManagementSidebarComponent,
    ManagementFooterComponent,
    ActionButtonComponent,
    AlertComponent,
    LoadingStateComponent,
  ],
  templateUrl: './account-layout.component.html',
  styleUrl: './account-layout.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AccountLayoutComponent {
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  private readonly favoritesStore = inject(PropertyFavoritesStore);

  readonly session = inject(AuthSessionService);

  readonly sidebarOpen = signal(false);
  readonly logoutPending = signal(false);
  readonly logoutFailed = signal(false);

  readonly profile = computed<ManagementSidebarProfile>(() => ({
    name: this.session.displayName() ?? this.session.user()?.email ?? '',
    roleKey: 'account.space',
    email: this.session.user()?.email,
    phoneNumber: this.session.user()?.phoneNumber ?? undefined,
    editRoute: '/account/profile',
    editLabelKey: 'profile.edit',
  }));

  readonly sections = computed<readonly ManagementSidebarSection[]>(() => {
    const role = this.session.user()?.role;
    const isAgencyOrNotary =
      role === 'Agent immobilier' || role === 'Agent gestionnaire' || role === 'Notaire';

    const links = [
      {
        id: 'dashboard',
        labelKey: 'accountDashboard.title',
        route: '/account/dashboard',
        iconSrc: 'icons/agency-management/nav-dashboard.svg',
      },
      {
        id: 'favorites',
        labelKey: 'myFavorites.title',
        route: '/account/favorites',
        iconSrc: 'icons/property-detail/favorite.svg',
        count: this.favoritesStore.count(),
      },
      {
        id: 'appointments',
        labelKey: 'appointments.title',
        route: '/account/appointments',
        iconSrc: 'icons/property-detail/calendar.svg',
      },
      {
        id: 'reviews',
        labelKey: 'mesAvis.menu',
        route: '/account/reviews',
        iconSrc: 'icons/property-detail/star.svg',
      },
      {
        id: 'profile',
        labelKey: 'profile.title',
        route: '/account/profile',
        iconSrc: 'icons/faq/category-account.svg',
      },
      {
        id: 'properties',
        labelKey: 'myProperties.title',
        route: '/account/properties',
        iconSrc: 'icons/agency-management/nav-listings.svg',
      },
      ...(!isAgencyOrNotary
        ? [
            {
              id: 'subscription',
              labelKey: 'agencyManagement.subscription.title',
              route: '/account/subscription',
              iconSrc: 'icons/agency-subscription/plans.svg',
            },
          ]
        : []),
    ];

    return [
      {
        id: 'personal',
        titleKey: 'account.navigation.personal',
        links,
      },
    ];
  });

  constructor() {
    if (this.session.status() === 'idle') {
      this.session.refresh();
    }
  }

  toggleSidebar(): void {
    this.sidebarOpen.update((open) => !open);
  }

  closeSidebar(): void {
    this.sidebarOpen.set(false);
  }

  retrySession(): void {
    this.session.refresh();
  }

  logout(): void {
    if (this.logoutPending() || !this.session.isAuthenticated()) {
      return;
    }

    this.logoutPending.set(true);
    this.logoutFailed.set(false);

    this.session
      .logout()
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.logoutPending.set(false)),
      )
      .subscribe({
        next: () => {
          this.closeSidebar();
          void this.router.navigate(['/']);
        },
        error: () => {
          this.logoutFailed.set(true);
        },
      });
  }
}

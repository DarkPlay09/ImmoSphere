import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  signal,
} from '@angular/core';

import { takeUntilDestroyed } from '@angular/core/rxjs-interop';

import { ActivatedRoute, Router, RouterOutlet } from '@angular/router';

import { finalize } from 'rxjs';

import { AuthSessionService } from '../../features/auth/data-access/auth-session.service';

import { AlertComponent } from '../../shared/ui/alert/alert.component';

import { ManagementLayoutComponent } from '../management/management-layout/management-layout.component';

import { ManagementHeaderComponent } from '../management/management-header/management-header.component';

import { ManagementSidebarComponent } from '../management/management-sidebar/management-sidebar.component';

import { ManagementFooterComponent } from '../management/management-footer/management-footer.component';

import type {
  ManagementSidebarProfile,
  ManagementSidebarSection,
} from '../management/models/management-sidebar.model';

import { NotaryRequestsService } from '../../features/notary-management/data-access/notary-requests.service';

import { NOTARY_MANAGEMENT_SECTIONS } from './notary-management-navigation';

@Component({
  selector: 'app-notary-management-layout',

  standalone: true,

  providers: [NotaryRequestsService],

  imports: [
    RouterOutlet,
    AlertComponent,
    ManagementLayoutComponent,
    ManagementHeaderComponent,
    ManagementSidebarComponent,
    ManagementFooterComponent,
  ],

  templateUrl: './notary-management-layout.component.html',
  styleUrl: './notary-management-layout.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotaryManagementLayoutComponent {
  private readonly router = inject(Router);

  private readonly route = inject(ActivatedRoute);

  private readonly destroyRef = inject(DestroyRef);

  private readonly session = inject(AuthSessionService);

  private readonly requestsService = inject(NotaryRequestsService);

  // ==========================================
  // NAVIGATION
  // ==========================================

  readonly sections = computed<readonly ManagementSidebarSection[]>(() => {
    if (!this.isPreview) {
      return NOTARY_MANAGEMENT_SECTIONS.map((section) => ({
        ...section,
        links: section.links.map((link) => link.id === 'requests'
          ? { ...link, count: this.requestsService.pendingCount() }
          : link),
      }));
    }

    return NOTARY_MANAGEMENT_SECTIONS.map((section) => ({
      ...section,

      links: section.links.map((link) => ({
        ...link,

        route:
          typeof link.route === 'string' &&
          (link.route === '/notary' || link.route.startsWith('/notary/'))
            ? `/__preview${link.route}`
            : null,
      })),
    }));
  });

  readonly sidebarOpen = signal(false);

  // ==========================================
  // SESSION
  // ==========================================

  readonly logoutPending = signal(false);

  readonly logoutFailed = signal(false);

  readonly userName = computed(() => {
    if (this.isPreview) {
      return '';
    }

    return this.session.displayName() ?? this.session.user()?.email ?? '';
  });

  // ==========================================
  // PROFIL DU NOTAIRE
  // ==========================================

  readonly notaryCard = computed<ManagementSidebarProfile>(() => ({
    name: this.userName(),
    roleKey: 'management.roles.notary',
    avatarShape: 'square',
    avatarInitials: '',
  }));

  // ==========================================
  // MODE APERÇU
  // ==========================================

  readonly isPreview = this.route.snapshot.data['preview'] === true;

  constructor() {
    if (!this.isPreview) {
      this.requestsService.load();
    }
  }

  // ==========================================
  // SIDEBAR
  // ==========================================

  toggleSidebar(): void {
    this.sidebarOpen.update((open) => !open);
  }

  closeSidebar(): void {
    this.sidebarOpen.set(false);
  }

  // ==========================================
  // DÉCONNEXION
  // ==========================================

  logout(): void {
    if (this.isPreview || this.logoutPending()) {
      return;
    }

    this.logoutPending.set(true);
    this.logoutFailed.set(false);

    this.session
      .logout()
      .pipe(
        takeUntilDestroyed(this.destroyRef),

        finalize(() => {
          this.logoutPending.set(false);
        }),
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

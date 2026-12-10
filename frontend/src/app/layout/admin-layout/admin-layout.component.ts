import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterOutlet } from '@angular/router';
import { filter, finalize } from 'rxjs';

import { AdminAccessStore } from '../../features/admin/data-access/admin-access.store';
import { AdminCountersStore } from '../../features/admin/data-access/admin-counters.store';
import { AuthSessionService } from '../../features/auth/data-access/auth-session.service';
import { AlertComponent } from '../../shared/ui/alert/alert.component';
import { ManagementFooterComponent } from '../management/management-footer/management-footer.component';
import { ManagementHeaderComponent } from '../management/management-header/management-header.component';
import { ManagementLayoutComponent } from '../management/management-layout/management-layout.component';
import { ManagementSidebarComponent } from '../management/management-sidebar/management-sidebar.component';
import type { ManagementSidebarProfile } from '../management/models/management-sidebar.model';
import { ADMIN_NAVIGATION_SECTIONS, ADMIN_ROOT, withBadgeCounts } from './admin-navigation';

/**
 * Socle de l'espace administrateur (maquettes 326:10918 et 377:1928) :
 * barre supérieure avec badge ADMINISTRATION, menu latéral par sections, retour au site public et déconnexion.
 */
@Component({
  selector: 'app-admin-layout',
  standalone: true,
  imports: [
    RouterOutlet,
    AlertComponent,
    ManagementLayoutComponent,
    ManagementHeaderComponent,
    ManagementSidebarComponent,
    ManagementFooterComponent,
  ],
  templateUrl: './admin-layout.component.html',
  styleUrl: './admin-layout.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminLayoutComponent {
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly session = inject(AuthSessionService);
  private readonly accessStore = inject(AdminAccessStore);
  private readonly countersStore = inject(AdminCountersStore);

  readonly adminRoot = ADMIN_ROOT;
  readonly sections = computed(() =>
    withBadgeCounts(ADMIN_NAVIGATION_SECTIONS, this.countersStore.counters()),
  );

  readonly sidebarOpen = signal(false);
  readonly logoutPending = signal(false);
  readonly logoutFailed = signal(false);

  readonly userName = computed(() => {
    const profile = this.accessStore.profile();
    if (profile) {
      const fullName = `${profile.prenom} ${profile.nom}`.trim();
      if (fullName) {
        return fullName;
      }
      return profile.email;
    }

    return this.session.displayName() ?? this.session.user()?.email ?? '';
  });

  readonly adminCard = computed<ManagementSidebarProfile>(() => ({
    name: this.userName(),
    roleKey: 'management.roles.admin',
    avatarShape: 'circle',
    verified: true,
  }));

  constructor() {
    // Les badges suivent les décisions prises : rechargés à l'ouverture et à chaque navigation.
    this.countersStore.refresh();
    this.router.events
      .pipe(
        filter((event) => event instanceof NavigationEnd),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(() => this.countersStore.refresh());
  }

  toggleSidebar(): void {
    this.sidebarOpen.update((open) => !open);
  }

  closeSidebar(): void {
    this.sidebarOpen.set(false);
  }

  logout(): void {
    if (this.logoutPending()) {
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
          this.accessStore.clear();
          this.closeSidebar();
          void this.router.navigate(['/']);
        },
        error: () => this.logoutFailed.set(true),
      });
  }
}

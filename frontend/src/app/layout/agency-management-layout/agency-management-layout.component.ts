import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router, RouterOutlet } from '@angular/router';
import { finalize } from 'rxjs';

import { AuthSessionService } from '../../features/auth/data-access/auth-session.service';
import { AgencyProfileStore } from '../../features/agency-management/data-access/agency-profile.store';
import { resolveApiImageUrl } from '../../shared/properties/mappers/property-search.mapper';
import { AlertComponent } from '../../shared/ui/alert/alert.component';
import { ManagementFooterComponent } from '../management/management-footer/management-footer.component';
import { ManagementHeaderComponent } from '../management/management-header/management-header.component';
import { ManagementLayoutComponent } from '../management/management-layout/management-layout.component';
import { ManagementSidebarComponent } from '../management/management-sidebar/management-sidebar.component';
import type {
  ManagementSidebarProfile,
  ManagementSidebarSection,
} from '../management/models/management-sidebar.model';
import { AGENCY_MANAGEMENT_SECTIONS } from './agency-management-navigation';

/**
 * Espace de gestion de l'agence (UC26) : barre du haut, menu latéral et pied de page partagés.
 * L'accès est contrôlé par `agencyManagerGuard`, qui a déjà chargé le profil de l'agence.
 */
@Component({
  selector: 'app-agency-management-layout',
  standalone: true,
  imports: [
    RouterOutlet,
    AlertComponent,
    ManagementLayoutComponent,
    ManagementHeaderComponent,
    ManagementSidebarComponent,
    ManagementFooterComponent,
  ],
  templateUrl: './agency-management-layout.component.html',
  styleUrl: './agency-management-layout.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyManagementLayoutComponent {
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly session = inject(AuthSessionService);
  private readonly store = inject(AgencyProfileStore);

  readonly sections: readonly ManagementSidebarSection[] = AGENCY_MANAGEMENT_SECTIONS;

  readonly sidebarOpen = signal(false);
  readonly logoutPending = signal(false);
  readonly logoutFailed = signal(false);

  readonly userName = computed(() => this.session.displayName() ?? this.session.user()?.email ?? '');

  /** Carte de l'agence en tête du menu : logo (sinon carré gris sans texte), nom, « Espace de gestion », rôle. */
  readonly agencyCard = computed<ManagementSidebarProfile>(() => {
    const profile = this.store.profile();
    return {
      name: profile?.name ?? '',
      subtitleKey: 'management.sidebar.managementArea',
      roleKey: 'management.roles.agencyManager',
      imageSrc: resolveApiImageUrl(profile?.logoUrl ?? null) ?? undefined,
      avatarShape: 'square',
      avatarInitials: '',
    };
  });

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
          this.store.clear();
          this.closeSidebar();
          void this.router.navigate(['/']);
        },
        error: () => this.logoutFailed.set(true),
      });
  }
}

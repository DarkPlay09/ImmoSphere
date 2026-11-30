import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';

import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

import { ManagementSidebarProfileComponent } from '../management-sidebar-profile/management-sidebar-profile.component';

import { ManagementSidebarSectionComponent } from '../management-sidebar-section/management-sidebar-section.component';

import { ManagementSidebarLinkComponent } from '../management-sidebar-link/management-sidebar-link.component';

import type {
  ManagementSidebarProfile,
  ManagementSidebarSection,
} from '../models/management-sidebar.model';

@Component({
  selector: 'app-management-sidebar',
  standalone: true,

  imports: [
    RouterLink,
    TranslatePipe,
    ManagementSidebarProfileComponent,
    ManagementSidebarSectionComponent,
    ManagementSidebarLinkComponent,
  ],

  templateUrl: './management-sidebar.component.html',
  styleUrl: './management-sidebar.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ManagementSidebarComponent {
  // ==========================================
  // CONFIGURATION
  // ==========================================

  readonly profile = input.required<ManagementSidebarProfile>();

  readonly sections = input.required<readonly ManagementSidebarSection[]>();

  readonly publicRoute = input('/');

  readonly showPublicLink = input(true);

  readonly showLogout = input(true);

  readonly logoutPending = input(false);

  // ==========================================
  // ÉVÉNEMENTS
  // ==========================================

  readonly linkSelected = output<void>();

  readonly logoutRequested = output<void>();

  // ==========================================
  // NAVIGATION
  // ==========================================

  onLinkSelected(): void {
    this.linkSelected.emit();
  }

  onPublicLinkClick(event: MouseEvent): void {
    if (event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) {
      return;
    }

    this.linkSelected.emit();
  }

  // ==========================================
  // DÉCONNEXION
  // ==========================================

  requestLogout(): void {
    if (this.logoutPending()) {
      return;
    }

    this.logoutRequested.emit();
  }
}

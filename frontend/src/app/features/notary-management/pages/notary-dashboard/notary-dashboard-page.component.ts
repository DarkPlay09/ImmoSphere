import { ChangeDetectionStrategy, Component, computed, signal } from '@angular/core';

import { ManagementPageHeaderComponent } from '../../../../layout/management/management-page-header/management-page-header.component';

import { EmptyStateComponent } from '../../../../shared/ui/empty-state/empty-state.component';

import type { NotaryDashboardState } from '../../models/notary-dashboard.model';

import { notaryDashboardStatCards } from './notary-dashboard-view';

@Component({
  selector: 'app-notary-dashboard-page',

  standalone: true,

  imports: [ManagementPageHeaderComponent, EmptyStateComponent],

  templateUrl: './notary-dashboard-page.component.html',

  styleUrl: './notary-dashboard-page.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotaryDashboardPageComponent {
  // ==========================================
  // ÉTAT DU TABLEAU DE BORD
  // ==========================================

  private readonly dashboardState = signal<NotaryDashboardState>({
    status: 'unavailable',
  });

  readonly state = this.dashboardState.asReadonly();

  readonly dashboard = computed(() => {
    const state = this.state();

    return state.status === 'loaded' ? state.dashboard : null;
  });

  // ==========================================
  // STATISTIQUES
  // ==========================================

  readonly statCards = computed(() => notaryDashboardStatCards(this.dashboard()?.counts ?? null));

  // ==========================================
  // DEMANDES D'ASSOCIATION
  // ==========================================

  readonly pendingRequests = computed(() => this.dashboard()?.pendingRequests ?? []);

  // ==========================================
  // CLIENTS
  // ==========================================

  readonly recentClients = computed(() => this.dashboard()?.recentClients ?? []);

  // ==========================================
  // DOCUMENTS
  // ==========================================

  readonly recentDocuments = computed(() => this.dashboard()?.recentDocuments ?? []);

  // ==========================================
  // DOSSIERS
  // ==========================================

  readonly recentCases = computed(() => this.dashboard()?.recentCases ?? []);

  readonly totalAccessibleCases = computed(() => this.dashboard()?.totalAccessibleCases ?? null);

  // ==========================================
  // ERREURS
  // ==========================================

  readonly errorKey = computed(() => {
    const state = this.state();

    return state.status === 'error' ? state.errorKey : null;
  });
}

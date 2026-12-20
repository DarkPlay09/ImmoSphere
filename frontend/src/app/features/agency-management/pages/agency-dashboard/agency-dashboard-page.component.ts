import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { Observable, catchError, map, of, switchMap, tap } from 'rxjs';

import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { EmptyStateComponent } from '../../../../shared/ui/empty-state/empty-state.component';
import { AgencyDashboardListingsTableComponent } from '../../components/agency-dashboard-listings-table/agency-dashboard-listings-table.component';
import { AgencyDashboardRequestCardComponent } from '../../components/agency-dashboard-request-card/agency-dashboard-request-card.component';
import { AgencyDashboardStatCardComponent } from '../../components/agency-dashboard-stat-card/agency-dashboard-stat-card.component';
import { AgencyDashboardService } from '../../data-access/agency-dashboard.service';
import { AgencyMemberStore } from '../../data-access/agency-member.store';
import { AgencyProfileStore } from '../../data-access/agency-profile.store';
import { AgencyDashboard, AgencyDashboardCounts } from '../../models/agency-dashboard.model';
import { dashboardStatCards, loadErrorKey, newRequestsBadgeKey } from './agency-dashboard-view';

/** État du chargement : un seul signal plutôt que plusieurs booléens. */
type DashboardState =
  | { status: 'loading' }
  | { status: 'error'; errorKey: string }
  | { status: 'loaded'; dashboard: AgencyDashboard };

const NO_COUNTS: AgencyDashboardCounts = {
  activeListings: 0,
  drafts: 0,
  pendingVisits: 0,
  pendingModifications: 0,
};

/** Nombre de cartes fantômes affichées pendant le chargement (les quatre chiffres de la maquette). */
const SKELETON_CARDS = [1, 2, 3, 4] as const;

/**
 * Tableau de bord de l'agence (UC26, US 26.9, maquettes 336:2 et 392:4725) : page d'accueil de l'espace de gestion.
 * Une seule requête : chiffres de l'agence, deux prochaines demandes de visite et quatre dernières annonces.
 */
@Component({
  selector: 'app-agency-dashboard-page',
  standalone: true,
  imports: [
    RouterLink,
    TranslatePipe,
    AlertComponent,
    EmptyStateComponent,
    AgencyDashboardStatCardComponent,
    AgencyDashboardRequestCardComponent,
    AgencyDashboardListingsTableComponent,
  ],
  templateUrl: './agency-dashboard-page.component.html',
  styleUrl: './agency-dashboard-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyDashboardPageComponent {
  private readonly api = inject(AgencyDashboardService);
  private readonly profileStore = inject(AgencyProfileStore);
  private readonly memberStore = inject(AgencyMemberStore);

  readonly skeletonCards = SKELETON_CARDS;
  readonly state = signal<DashboardState>({ status: 'loading' });

  readonly isManager = computed(() => this.memberStore.isManager());
  readonly isSimpleAgent = computed(() => this.memberStore.member() !== null && !this.memberStore.isManager());
  readonly agencyName = computed(() => {
    const memberAgency = this.memberStore.member()?.agency;
    const profile = this.profileStore.profile();
    return (profile && (!memberAgency || profile.id === memberAgency.id) ? profile.name : memberAgency?.name) ?? '';
  });
  readonly welcomeKey = computed(() => {
    const hasName = this.agencyName().length > 0;
    if (this.isSimpleAgent()) {
      return hasName ? 'agencyManagement.dashboard.welcomeAgent' : 'agencyManagement.dashboard.welcomeAgentGeneric';
    }
    return hasName ? 'agencyManagement.dashboard.welcome' : 'agencyManagement.dashboard.welcomeGeneric';
  });
  readonly listingsDescriptionKey = computed(() =>
    this.isSimpleAgent()
      ? 'agencyManagement.dashboard.listings.descriptionAgent'
      : 'agencyManagement.dashboard.listings.description',
  );
  readonly listingsEmptyDescriptionKey = computed(() =>
    this.isSimpleAgent()
      ? 'agencyManagement.dashboard.listings.empty.descriptionAgent'
      : 'agencyManagement.dashboard.listings.empty.description',
  );
  readonly dashboard = computed(() => {
    const state = this.state();
    return state.status === 'loaded' ? state.dashboard : null;
  });
  readonly errorKey = computed(() => {
    const state = this.state();
    return state.status === 'error' ? state.errorKey : null;
  });
  readonly statCards = computed(() => dashboardStatCards(this.dashboard()?.counts ?? NO_COUNTS));
  readonly pendingRequests = computed(() => this.dashboard()?.pendingRequests ?? []);
  readonly listings = computed(() => this.dashboard()?.listings ?? []);
  readonly pendingCount = computed(() => this.dashboard()?.counts.pendingVisits ?? 0);
  readonly newRequestsKey = computed(() => newRequestsBadgeKey(this.pendingCount()));

  private readonly attempt = signal(0);

  constructor() {
    toObservable(this.attempt)
      .pipe(
        tap(() => this.state.set({ status: 'loading' })),
        switchMap(() => this.load()),
        takeUntilDestroyed(),
      )
      .subscribe((state) => this.state.set(state));
  }

  retry(): void {
    this.attempt.update((value) => value + 1);
  }

  private load(): Observable<DashboardState> {
    return this.api.getDashboard().pipe(
      map((dashboard): DashboardState => ({ status: 'loaded', dashboard })),
      catchError((error: unknown) => of<DashboardState>({ status: 'error', errorKey: loadErrorKey(error) })),
    );
  }
}

import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { Observable, catchError, map, of, switchMap, tap } from 'rxjs';

import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { ConfirmDialogComponent } from '../../../../shared/ui/confirm-dialog/confirm-dialog.component';
import { EmptyStateComponent } from '../../../../shared/ui/empty-state/empty-state.component';
import { AgencyCancelSaleDialogComponent } from '../../components/agency-cancel-sale-dialog/agency-cancel-sale-dialog.component';
import {
  AgencyDashboardListingsTableComponent,
  DashboardListingActionEvent,
} from '../../components/agency-dashboard-listings-table/agency-dashboard-listings-table.component';
import { AgencyDashboardRequestCardComponent } from '../../components/agency-dashboard-request-card/agency-dashboard-request-card.component';
import { AgencyDashboardStatCardComponent } from '../../components/agency-dashboard-stat-card/agency-dashboard-stat-card.component';
import { AgencyReassignAgentDialogComponent } from '../../components/agency-reassign-agent-dialog/agency-reassign-agent-dialog.component';
import { AgencyDashboardService } from '../../data-access/agency-dashboard.service';
import { AgencyListingsOptionsService } from '../../data-access/agency-listings-options.service';
import { AgencyListingsService } from '../../data-access/agency-listings.service';
import { AgencyMemberStore } from '../../data-access/agency-member.store';
import { AgencyProfileStore } from '../../data-access/agency-profile.store';
import { AgencyDashboard, AgencyDashboardCounts } from '../../models/agency-dashboard.model';
import { AgencyListing, AgencyListingsOption } from '../../models/agency-listings.model';
import { listingActionErrorKey } from '../agency-listings/agency-listings-view';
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
    ConfirmDialogComponent,
    EmptyStateComponent,
    AgencyCancelSaleDialogComponent,
    AgencyDashboardStatCardComponent,
    AgencyDashboardRequestCardComponent,
    AgencyDashboardListingsTableComponent,
    AgencyReassignAgentDialogComponent,
  ],
  templateUrl: './agency-dashboard-page.component.html',
  styleUrl: './agency-dashboard-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyDashboardPageComponent {
  private readonly api = inject(AgencyDashboardService);
  private readonly profileStore = inject(AgencyProfileStore);
  private readonly memberStore = inject(AgencyMemberStore);
  private readonly listingsApi = inject(AgencyListingsService, { optional: true });
  private readonly optionsApi = inject(AgencyListingsOptionsService, { optional: true });
  private readonly destroyRef = inject(DestroyRef);

  readonly activeAgents = signal<AgencyListingsOption[]>([]);
  readonly reassignCandidate = signal<AgencyListing | null>(null);
  readonly cancelSaleCandidate = signal<AgencyListing | null>(null);
  readonly unpublishCandidate = signal<AgencyListing | null>(null);
  readonly actionBusy = signal(false);
  readonly actionErrorKey = signal<string | null>(null);
  readonly actionSuccessKey = signal<string | null>(null);
  readonly unpublishParams = computed(() => ({
    title: this.unpublishCandidate()?.title ?? '',
  }));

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

  onListingAction(event: DashboardListingActionEvent): void {
    this.actionErrorKey.set(null);
    this.actionSuccessKey.set(null);

    if (event.action === 'reassign') {
      this.openReassign(event.listing);
    } else if (event.action === 'cancelSale') {
      this.cancelSaleCandidate.set(event.listing);
    } else if (event.action === 'unpublish') {
      this.unpublishCandidate.set(event.listing);
    }
  }

  closeListingDialogs(): void {
    if (this.actionBusy()) {
      return;
    }
    this.reassignCandidate.set(null);
    this.cancelSaleCandidate.set(null);
    this.unpublishCandidate.set(null);
    this.actionErrorKey.set(null);
  }

  confirmReassign(payload: { listing: AgencyListing; agentId: number }): void {
    if (!this.listingsApi || this.actionBusy()) {
      return;
    }
    this.executeAction(
      this.listingsApi.reassignAgent(payload.listing.id, payload.agentId),
      'agencyManagement.listings.reassign.success',
    );
  }

  confirmCancelSale(listing: AgencyListing): void {
    if (!this.listingsApi || this.actionBusy()) {
      return;
    }
    this.executeAction(
      this.listingsApi.cancelSale(listing.id),
      'agencyManagement.listings.cancelSale.success',
    );
  }

  confirmUnpublish(): void {
    const target = this.unpublishCandidate();
    if (!target || !this.listingsApi || this.actionBusy()) {
      return;
    }
    this.executeAction(
      this.listingsApi.unpublishListing(target.id),
      'agencyManagement.dashboard.listings.unpublishDialog.success',
    );
  }

  private openReassign(listing: AgencyListing): void {
    this.reassignCandidate.set(listing);
    if (this.activeAgents().length > 0 || !this.optionsApi) {
      return;
    }
    this.optionsApi
      .getOptions(true)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((options) => {
        this.activeAgents.set(options.activeAgents ?? options.agents ?? []);
      });
  }

  private executeAction(request$: Observable<void>, successKey: string): void {
    this.actionBusy.set(true);
    this.actionErrorKey.set(null);
    request$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.actionBusy.set(false);
        this.reassignCandidate.set(null);
        this.cancelSaleCandidate.set(null);
        this.unpublishCandidate.set(null);
        this.actionSuccessKey.set(successKey);
        this.retry();
      },
      error: (error: unknown) => {
        this.actionBusy.set(false);
        this.actionErrorKey.set(listingActionErrorKey(error, 'agencyManagement.dashboard.errors.server'));
      },
    });
  }

  private load(): Observable<DashboardState> {
    return this.api.getDashboard().pipe(
      map((dashboard): DashboardState => ({ status: 'loaded', dashboard })),
      catchError((error: unknown) => of<DashboardState>({ status: 'error', errorKey: loadErrorKey(error) })),
    );
  }
}

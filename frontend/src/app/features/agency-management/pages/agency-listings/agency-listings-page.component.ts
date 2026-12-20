import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { Observable, Subject, catchError, debounceTime, distinctUntilChanged, map, of, skip, switchMap, tap } from 'rxjs';

import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { EmptyStateComponent } from '../../../../shared/ui/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';
import { AgencyCancelSaleDialogComponent } from '../../components/agency-cancel-sale-dialog/agency-cancel-sale-dialog.component';
import { AgencyListingRowComponent } from '../../components/agency-listing-row/agency-listing-row.component';
import { AgencyListingsFiltersComponent } from '../../components/agency-listings-filters/agency-listings-filters.component';
import { AgencyListingsPaginationComponent } from '../../components/agency-listings-pagination/agency-listings-pagination.component';
import { AgencyListingsStatsComponent } from '../../components/agency-listings-stats/agency-listings-stats.component';
import { AgencyReassignAgentDialogComponent } from '../../components/agency-reassign-agent-dialog/agency-reassign-agent-dialog.component';
import { AgencyListingsOptionsService } from '../../data-access/agency-listings-options.service';
import { AGENCY_LISTINGS_PAGE_SIZE, AgencyListingsService } from '../../data-access/agency-listings.service';
import { AgencyMemberStore } from '../../data-access/agency-member.store';
import {
  AgencyListing,
  AgencyListingSort,
  AgencyListingTab,
  AgencyListingsFilters,
  AgencyListingsPage,
  DEFAULT_AGENCY_LISTINGS_FILTERS,
} from '../../models/agency-listings.model';
import {
  LISTING_TAB_QUERY_PARAM,
  emptyStateKeys,
  listingActionErrorKey,
  loadErrorKey,
  parseListingTab,
  parsePositiveId,
} from './agency-listings-view';

/** Délai après la dernière frappe avant d'interroger l'API. */
export const LISTINGS_SEARCH_DEBOUNCE_MS = 300;

type ListingsResult = { page: AgencyListingsPage } | { errorKey: string };

const NO_COUNTS = { all: 0, published: 0, drafts: 0, withdrawn: 0, archived: 0 };
const NO_INDICATORS = { active: 0, underOption: 0, drafts: 0, soldThisQuarter: 0 };

/**
 * Annonces de l'agence (UC26, US 26.3, maquette 336:406) : les annonces de tous les agents de l'agence du gestionnaire,
 * avec l'agent responsable. Recherche, onglets, filtres, tri et pagination sont traités par l'API.
 * `?agent=<id>` (lien de la page Équipe) applique le filtre par agent à l'ouverture.
 */
@Component({
  selector: 'app-agency-listings-page',
  standalone: true,
  imports: [
    RouterLink,
    TranslatePipe,
    AlertComponent,
    EmptyStateComponent,
    LoadingStateComponent,
    AgencyListingRowComponent,
    AgencyListingsFiltersComponent,
    AgencyListingsPaginationComponent,
    AgencyListingsStatsComponent,
    AgencyReassignAgentDialogComponent,
    AgencyCancelSaleDialogComponent,
  ],
  templateUrl: './agency-listings-page.component.html',
  styleUrl: './agency-listings-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyListingsPageComponent {
  private readonly api = inject(AgencyListingsService);
  private readonly memberStore = inject(AgencyMemberStore);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);

  readonly pageSize = AGENCY_LISTINGS_PAGE_SIZE;
  readonly isManager = computed(() => this.memberStore.isManager());
  readonly isSimpleAgent = computed(() => this.memberStore.member() !== null && !this.memberStore.isManager());
  readonly showAgentFilter = computed(() => !this.isSimpleAgent());
  readonly descriptionKey = computed(() =>
    this.isSimpleAgent() ? 'agencyManagement.listings.descriptionAgent' : 'agencyManagement.listings.description',
  );
  readonly options = toSignal(inject(AgencyListingsOptionsService).getOptions(this.showAgentFilter()));
  readonly activeAgents = computed(() => this.options()?.activeAgents ?? this.options()?.agents ?? []);
  readonly canReassign = computed(() => this.isManager() && this.activeAgents().length > 0);

  readonly reassignCandidate = signal<AgencyListing | null>(null);
  readonly cancelSaleCandidate = signal<AgencyListing | null>(null);
  readonly actionBusy = signal(false);
  readonly actionErrorKey = signal<string | null>(null);
  readonly actionSuccessKey = signal<string | null>(null);

  /** Texte saisi, affiché tout de suite ; le filtre envoyé à l'API suit après le délai. */
  readonly queryText = signal('');
  readonly filters = signal<AgencyListingsFilters>({
    ...DEFAULT_AGENCY_LISTINGS_FILTERS,
    agentId: parsePositiveId(this.route.snapshot.queryParamMap.get('agent')),
    tab: parseListingTab(this.route.snapshot.queryParamMap.get(LISTING_TAB_QUERY_PARAM)),
  });
  readonly loading = signal(true);
  readonly result = signal<AgencyListingsPage | null>(null);
  readonly errorKey = signal<string | null>(null);

  readonly listings = computed(() => this.result()?.items ?? []);
  readonly counts = computed(() => this.result()?.counts ?? NO_COUNTS);
  readonly indicators = computed(() => this.result()?.indicators ?? NO_INDICATORS);
  readonly total = computed(() => this.result()?.total ?? 0);
  readonly emptyKeys = computed(() => {
    const keys = emptyStateKeys(this.filters());
    if (this.isSimpleAgent() && keys.title === 'agencyManagement.listings.empty.title') {
      return {
        title: 'agencyManagement.listings.emptyAgent.title',
        description: 'agencyManagement.listings.emptyAgent.description',
      };
    }
    return keys;
  });

  private readonly typedQueries = new Subject<string>();
  private readonly attempt = signal(0);
  private readonly request = computed(() => ({ filters: this.filters(), attempt: this.attempt() }));

  constructor() {
    this.route.queryParamMap
      .pipe(
        skip(1),
        map((params) => parsePositiveId(params.get('agent'))),
        takeUntilDestroyed(),
      )
      .subscribe((agentId) => {
        if (this.filters().agentId !== agentId) {
          this.updateFilters({ agentId });
        }
      });

    this.typedQueries
      .pipe(debounceTime(LISTINGS_SEARCH_DEBOUNCE_MS), distinctUntilChanged(), takeUntilDestroyed())
      .subscribe((query) => this.updateFilters({ query: query.trim() }));

    // switchMap : une demande plus récente annule la requête précédente.
    toObservable(this.request)
      .pipe(
        tap(() => this.startLoading()),
        switchMap(({ filters }) => this.load(filters)),
        takeUntilDestroyed(),
      )
      .subscribe((result) => this.showResult(result));
  }

  onQueryChange(query: string): void {
    this.queryText.set(query);
    this.typedQueries.next(query);
  }

  onTabChange(tab: AgencyListingTab | null): void {
    this.updateFilters({ tab });
  }

  onAgentChange(agentId: number | null): void {
    this.updateFilters({ agentId });
  }

  onTransactionTypeChange(transactionTypeId: number | null): void {
    this.updateFilters({ transactionTypeId });
  }

  onPropertyTypeChange(propertyTypeId: number | null): void {
    this.updateFilters({ propertyTypeId });
  }

  onSortChange(sort: AgencyListingSort): void {
    this.updateFilters({ sort });
  }

  onPageChange(page: number): void {
    this.filters.update((filters) => ({ ...filters, page }));
  }

  retry(): void {
    this.attempt.update((attempt) => attempt + 1);
  }

  openReassignDialog(listing: AgencyListing): void {
    this.actionErrorKey.set(null);
    this.actionSuccessKey.set(null);
    this.reassignCandidate.set(listing);
  }

  closeReassignDialog(): void {
    if (!this.actionBusy()) {
      this.reassignCandidate.set(null);
      this.actionErrorKey.set(null);
    }
  }

  onReassignConfirmed(payload: { listing: AgencyListing; agentId: number }): void {
    if (this.actionBusy()) {
      return;
    }
    this.actionBusy.set(true);
    this.actionErrorKey.set(null);
    this.api
      .reassignAgent(payload.listing.id, payload.agentId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.actionBusy.set(false);
          this.reassignCandidate.set(null);
          this.actionSuccessKey.set('agencyManagement.listings.reassign.success');
          this.retry();
        },
        error: (error: unknown) => {
          this.actionBusy.set(false);
          this.actionErrorKey.set(listingActionErrorKey(error, 'agencyManagement.listings.reassign.errors.generic'));
        },
      });
  }

  openCancelSaleDialog(listing: AgencyListing): void {
    this.actionErrorKey.set(null);
    this.actionSuccessKey.set(null);
    this.cancelSaleCandidate.set(listing);
  }

  closeCancelSaleDialog(): void {
    if (!this.actionBusy()) {
      this.cancelSaleCandidate.set(null);
      this.actionErrorKey.set(null);
    }
  }

  onCancelSaleConfirmed(listing: AgencyListing): void {
    if (this.actionBusy()) {
      return;
    }
    this.actionBusy.set(true);
    this.actionErrorKey.set(null);
    this.api
      .cancelSale(listing.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.actionBusy.set(false);
          this.cancelSaleCandidate.set(null);
          this.actionSuccessKey.set('agencyManagement.listings.cancelSale.success');
          this.retry();
        },
        error: (error: unknown) => {
          this.actionBusy.set(false);
          this.actionErrorKey.set(listingActionErrorKey(error, 'agencyManagement.listings.cancelSale.errors.generic'));
        },
      });
  }

  /** Tout changement de filtre revient à la première page. */
  private updateFilters(change: Partial<AgencyListingsFilters>): void {
    this.filters.update((filters) => ({ ...filters, ...change, page: 1 }));
  }

  private load(filters: AgencyListingsFilters): Observable<ListingsResult> {
    return this.api.getListings(filters).pipe(
      map((page): ListingsResult => ({ page })),
      catchError((error: unknown) => of<ListingsResult>({ errorKey: loadErrorKey(error) })),
    );
  }

  private startLoading(): void {
    this.loading.set(true);
    this.errorKey.set(null);
  }

  private showResult(result: ListingsResult): void {
    this.loading.set(false);
    if ('errorKey' in result) {
      this.errorKey.set(result.errorKey);
      this.result.set(null);
    } else {
      this.result.set(result.page);
    }
  }
}

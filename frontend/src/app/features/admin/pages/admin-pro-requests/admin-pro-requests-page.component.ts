import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { Observable, Subject, catchError, debounceTime, distinctUntilChanged, map, of, switchMap, tap } from 'rxjs';

import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { EmptyStateComponent } from '../../../../shared/ui/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';
import { PaginationComponent } from '../../../../shared/ui/pagination/pagination.component';
import type { PaginationState } from '../../../../shared/ui/pagination/pagination.model';
import { AdminProRequestDetailDialogComponent } from '../../components/admin-pro-request-detail-dialog/admin-pro-request-detail-dialog.component';
import { AdminContentApiService } from '../../data-access/admin-content-api.service';
import { AdminCountersStore } from '../../data-access/admin-counters.store';
import type {
  ProRequestStatus,
  ProRequestSummary,
  ProRequestTab,
  ProRequestsFilters,
  ProRequestsPage,
} from '../../models/admin-content.model';
import { adminInitials } from '../admin-administrators/admin-administrators-view';
import { adminContentErrorKey, proRequestDisplayReference, requesterFullName } from '../admin-content-view';
import { formatDateTime, formatLocation } from '../admin-moderation-view';

export const ADMIN_PRO_REQUESTS_SEARCH_DEBOUNCE_MS = 300;
export const ADMIN_PRO_REQUESTS_PAGE_SIZE = 10;

type LoadResult = { page: ProRequestsPage } | { errorKey: string };

interface TabOption {
  readonly id: ProRequestTab;
  readonly counter: 'enAttente' | 'acceptees' | 'refusees' | null;
}

const TABS: readonly TabOption[] = [
  { id: 'toutes', counter: null },
  { id: 'en_attente', counter: 'enAttente' },
  { id: 'acceptees', counter: 'acceptees' },
  { id: 'refusees', counter: 'refusees' },
];

/**
 * Page « Demandes professionnelles » (UC 39, US 39.1, maquettes 323:3145 et 377:550) :
 * recherche, onglets par statut avec compteurs, tableau paginé côté serveur et modale d'examen.
 */
@Component({
  selector: 'app-admin-pro-requests-page',
  standalone: true,
  imports: [
    TranslatePipe,
    AlertComponent,
    EmptyStateComponent,
    LoadingStateComponent,
    PaginationComponent,
    AdminProRequestDetailDialogComponent,
  ],
  templateUrl: './admin-pro-requests-page.component.html',
  styleUrl: './admin-pro-requests-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminProRequestsPageComponent {
  private readonly api = inject(AdminContentApiService);
  private readonly countersStore = inject(AdminCountersStore);
  private readonly translate = inject(TranslateService);

  readonly tabs = TABS;
  readonly queryText = signal('');
  readonly filters = signal<ProRequestsFilters>({
    query: '',
    statut: 'en_attente',
    page: 1,
    pageSize: ADMIN_PRO_REQUESTS_PAGE_SIZE,
  });
  readonly loading = signal(true);
  readonly errorKey = signal<string | null>(null);
  readonly noticeKey = signal<string | null>(null);
  readonly selected = signal<ProRequestSummary | null>(null);
  readonly pageData = signal<ProRequestsPage>({
    elements: [],
    total: 0,
    page: 1,
    taillePage: ADMIN_PRO_REQUESTS_PAGE_SIZE,
    totalPages: 1,
    compteurs: { enAttente: 0, acceptees: 0, refusees: 0 },
  });

  readonly currentLang = toSignal(this.translate.onLangChange.pipe(map((event) => event.lang)), {
    initialValue: this.translate.getCurrentLang() || 'fr',
  });

  readonly requests = computed(() => this.pageData().elements);

  private readonly typedQueries = new Subject<string>();
  private readonly reloadCounter = signal(0);
  private readonly request = computed(() => ({ filters: this.filters(), attempt: this.reloadCounter() }));

  constructor() {
    this.typedQueries
      .pipe(debounceTime(ADMIN_PRO_REQUESTS_SEARCH_DEBOUNCE_MS), distinctUntilChanged(), takeUntilDestroyed())
      .subscribe((query) => this.filters.update((current) => ({ ...current, query: query.trim(), page: 1 })));

    toObservable(this.request)
      .pipe(
        tap(() => {
          this.loading.set(true);
          this.errorKey.set(null);
        }),
        switchMap(({ filters }) => this.load(filters)),
        takeUntilDestroyed(),
      )
      .subscribe((result) => this.applyResult(result));
  }

  onSearchInput(event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    this.queryText.set(value);
    this.typedQueries.next(value);
  }

  setTab(statut: ProRequestTab): void {
    this.filters.update((current) => ({ ...current, statut, page: 1 }));
  }

  tabCount(tab: TabOption): number | null {
    return tab.counter ? this.pageData().compteurs[tab.counter] : null;
  }

  onPaginationChange(state: PaginationState): void {
    this.filters.update((current) => ({ ...current, page: state.page, pageSize: state.pageSize }));
  }

  retry(): void {
    this.reloadCounter.update((n) => n + 1);
  }

  open(request: ProRequestSummary): void {
    this.noticeKey.set(null);
    this.selected.set(request);
  }

  close(): void {
    this.selected.set(null);
  }

  onDecided(statut: ProRequestStatus): void {
    this.selected.set(null);
    this.noticeKey.set(statut === 'acceptee' ? 'admin.proRequests.notices.accepted' : 'admin.proRequests.notices.rejected');
    this.countersStore.refresh();
    this.retry();
  }

  onRefreshed(): void {
    this.countersStore.refresh();
    this.retry();
  }

  reference(request: ProRequestSummary): string {
    return proRequestDisplayReference(request);
  }

  fullName(request: ProRequestSummary): string {
    return requesterFullName(request);
  }

  initials(request: ProRequestSummary): string {
    return adminInitials({ prenom: request.demandeurPrenom, nom: request.demandeurNom });
  }

  location(request: ProRequestSummary): string {
    return formatLocation(request.localite, request.codePostal);
  }

  date(iso: string | null): string | null {
    return formatDateTime(iso, this.currentLang());
  }

  private load(filters: ProRequestsFilters): Observable<LoadResult> {
    return this.api.getProRequests(filters).pipe(
      map((page): LoadResult => ({ page })),
      catchError((error: unknown) => of<LoadResult>({ errorKey: adminContentErrorKey(error) })),
    );
  }

  private applyResult(result: LoadResult): void {
    this.loading.set(false);
    if ('errorKey' in result) {
      this.errorKey.set(result.errorKey);
      this.pageData.update((current) => ({ ...current, elements: [], total: 0, totalPages: 1 }));
    } else {
      this.pageData.set(result.page);
    }
  }
}

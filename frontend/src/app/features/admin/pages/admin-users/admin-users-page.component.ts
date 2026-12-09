import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { Observable, Subject, catchError, debounceTime, distinctUntilChanged, map, of, switchMap, tap } from 'rxjs';

import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { AvatarComponent } from '../../../../shared/ui/avatar/avatar.component';
import { EmptyStateComponent } from '../../../../shared/ui/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';
import { PaginationComponent } from '../../../../shared/ui/pagination/pagination.component';
import type { PaginationState } from '../../../../shared/ui/pagination/pagination.model';
import {
  AdminUserDetailDialogComponent,
  type UserModerationResult,
} from '../../components/admin-user-detail-dialog/admin-user-detail-dialog.component';
import { AdminModerationApiService } from '../../data-access/admin-moderation-api.service';
import type {
  AdminUserReportsFilter,
  AdminUserSort,
  AdminUserStatusFilter,
  AdminUserSummary,
  AdminUserTypeFilter,
  AdminUsersFilters,
  AdminUsersPage,
} from '../../models/admin-moderation.model';
import { adminFullName, adminInitials } from '../admin-administrators/admin-administrators-view';
import { formatShortDate, moderationErrorKey } from '../admin-moderation-view';

export const ADMIN_USERS_SEARCH_DEBOUNCE_MS = 300;
export const ADMIN_USERS_DEFAULT_PAGE_SIZE = 10;

const DEFAULT_FILTERS: AdminUsersFilters = {
  query: '',
  statut: 'tous',
  signalements: 'tous',
  typeCompte: 'tous',
  tri: 'recents',
  page: 1,
  pageSize: ADMIN_USERS_DEFAULT_PAGE_SIZE,
};

type LoadResult = { page: AdminUsersPage } | { errorKey: string };

interface Announcement {
  readonly key: string;
  readonly params: Record<string, string>;
}

/**
 * Page « Gestion des utilisateurs » (UC 32, US 32.1 à 32.5, maquettes 323:3693 et 377:867) :
 * recherche, filtres statut/signalements/type, tri, pagination serveur et modale de détail/modération.
 */
@Component({
  selector: 'app-admin-users-page',
  standalone: true,
  imports: [
    TranslatePipe,
    AlertComponent,
    AvatarComponent,
    EmptyStateComponent,
    LoadingStateComponent,
    PaginationComponent,
    AdminUserDetailDialogComponent,
  ],
  templateUrl: './admin-users-page.component.html',
  styleUrl: './admin-users-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminUsersPageComponent {
  private readonly api = inject(AdminModerationApiService);
  private readonly translate = inject(TranslateService);

  readonly queryText = signal('');
  readonly filters = signal<AdminUsersFilters>(DEFAULT_FILTERS);
  readonly loading = signal(true);
  readonly errorKey = signal<string | null>(null);
  readonly announcement = signal<Announcement | null>(null);
  readonly selectedUserId = signal<number | null>(null);
  readonly pageData = signal<AdminUsersPage>({
    items: [],
    totalCount: 0,
    page: 1,
    pageSize: ADMIN_USERS_DEFAULT_PAGE_SIZE,
    totalPages: 1,
    compteurs: { total: 0, actifs: 0, suspendus: 0, signalesEnAttente: 0 },
  });

  readonly currentLang = toSignal(
    this.translate.onLangChange.pipe(map((event) => event.lang)),
    { initialValue: this.translate.getCurrentLang() || 'fr' },
  );

  readonly users = computed(() => this.pageData().items);
  readonly hasActiveFilters = computed(() => {
    const f = this.filters();
    return (
      f.query.length > 0 ||
      f.statut !== 'tous' ||
      f.signalements !== 'tous' ||
      f.typeCompte !== 'tous' ||
      f.tri !== 'recents'
    );
  });

  readonly statusTabs: readonly AdminUserStatusFilter[] = ['tous', 'actifs', 'suspendus'];

  private readonly typedQueries = new Subject<string>();
  private readonly reloadCounter = signal(0);
  private readonly request = computed(() => ({
    filters: this.filters(),
    attempt: this.reloadCounter(),
  }));

  constructor() {
    this.typedQueries
      .pipe(debounceTime(ADMIN_USERS_SEARCH_DEBOUNCE_MS), distinctUntilChanged(), takeUntilDestroyed())
      .subscribe((query) =>
        this.filters.update((current) => ({ ...current, query: query.trim(), page: 1 })),
      );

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

  setStatusFilter(statut: AdminUserStatusFilter): void {
    this.filters.update((current) => ({ ...current, statut, page: 1 }));
  }

  onReportsFilterChange(event: Event): void {
    const signalements = (event.target as HTMLSelectElement).value as AdminUserReportsFilter;
    this.filters.update((current) => ({ ...current, signalements, page: 1 }));
  }

  onAccountTypeChange(event: Event): void {
    const typeCompte = (event.target as HTMLSelectElement).value as AdminUserTypeFilter;
    this.filters.update((current) => ({ ...current, typeCompte, page: 1 }));
  }

  onSortChange(event: Event): void {
    const tri = (event.target as HTMLSelectElement).value as AdminUserSort;
    this.filters.update((current) => ({ ...current, tri, page: 1 }));
  }

  resetFilters(): void {
    this.queryText.set('');
    this.filters.set(DEFAULT_FILTERS);
  }

  onPaginationChange(state: PaginationState): void {
    this.filters.update((current) => ({
      ...current,
      page: state.page,
      pageSize: state.pageSize,
    }));
  }

  retry(): void {
    this.reloadCounter.update((n) => n + 1);
  }

  openUser(userId: number): void {
    this.announcement.set(null);
    this.selectedUserId.set(userId);
  }

  closeUser(): void {
    this.selectedUserId.set(null);
  }

  onUserModerated(result: UserModerationResult): void {
    this.announcement.set({
      key: result.noticeKey,
      params: { name: result.userName },
    });
    this.retry();
  }

  fullName(user: AdminUserSummary): string {
    return adminFullName(user);
  }

  initials(user: AdminUserSummary): string {
    return adminInitials(user);
  }

  joinedDate(user: AdminUserSummary): string | null {
    return formatShortDate(user.dateInscriptionUtc, this.currentLang());
  }

  avatarTone(user: AdminUserSummary): string {
    if (user.statutCompte === 'suspendu_definitivement') {
      return 'danger';
    }
    if (user.statutCompte === 'suspendu_temporairement') {
      return 'neutral';
    }
    if (user.nombreSignalementsEnAttente > 0) {
      return 'warning';
    }
    if (user.typeCompte === 'agent' || user.typeCompte === 'notaire') {
      return 'accent';
    }
    return 'plum';
  }

  private load(filters: AdminUsersFilters): Observable<LoadResult> {
    return this.api.getUsers(filters).pipe(
      map((page): LoadResult => ({ page })),
      catchError((error: unknown) => of<LoadResult>({ errorKey: moderationErrorKey(error) })),
    );
  }

  private applyResult(result: LoadResult): void {
    this.loading.set(false);
    if ('errorKey' in result) {
      this.errorKey.set(result.errorKey);
      this.pageData.update((current) => ({ ...current, items: [], totalCount: 0, totalPages: 1 }));
    } else {
      this.pageData.set(result.page);
    }
  }
}

import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  computed,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { Observable, Subject, catchError, debounceTime, distinctUntilChanged, map, of, switchMap, tap } from 'rxjs';

import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { AvatarComponent } from '../../../../shared/ui/avatar/avatar.component';
import { ConfirmDialogComponent } from '../../../../shared/ui/confirm-dialog/confirm-dialog.component';
import { EmptyStateComponent } from '../../../../shared/ui/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';
import { PaginationComponent } from '../../../../shared/ui/pagination/pagination.component';
import type { PaginationState } from '../../../../shared/ui/pagination/pagination.model';
import { AdminAddDialogComponent } from '../../components/admin-add-dialog/admin-add-dialog.component';
import { AdminApiService } from '../../data-access/admin-api.service';
import type { AdminAccount, AdminAccountsPage, AdminListFilters } from '../../models/admin.model';
import {
  adminFullName,
  adminInitials,
  emptyAdministratorsKeys,
  formatAttributionDate,
  isAdminActive,
  isRevokedConflict,
  loadAdministratorsErrorKey,
  revokeAdminErrorKey,
} from './admin-administrators-view';

export const ADMIN_LIST_SEARCH_DEBOUNCE_MS = 300;
export const ADMIN_LIST_PAGE_SIZE = 20;

type LoadResult = { page: AdminAccountsPage } | { errorKey: string };

interface Announcement {
  readonly key: string;
  readonly params: Record<string, string>;
}

/**
 * Page « Administrateurs » (UC35, US 35.1 à 35.3, maquettes 326:10918 et 377:1928) :
 * liste paginée côté serveur, recherche, ajout d'un administrateur avec confirmation et retrait des droits.
 */
@Component({
  selector: 'app-admin-administrators-page',
  standalone: true,
  imports: [
    RouterLink,
    TranslatePipe,
    AlertComponent,
    AvatarComponent,
    ConfirmDialogComponent,
    EmptyStateComponent,
    LoadingStateComponent,
    PaginationComponent,
    AdminAddDialogComponent,
  ],
  templateUrl: './admin-administrators-page.component.html',
  styleUrl: './admin-administrators-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminAdministratorsPageComponent {
  private readonly api = inject(AdminApiService);
  private readonly translate = inject(TranslateService);
  private readonly destroyRef = inject(DestroyRef);

  readonly queryText = signal('');
  readonly filters = signal<AdminListFilters>({ query: '', page: 1, pageSize: ADMIN_LIST_PAGE_SIZE });
  readonly loading = signal(true);
  readonly errorKey = signal<string | null>(null);
  readonly pageData = signal<AdminAccountsPage>({
    items: [],
    totalCount: 0,
    page: 1,
    pageSize: ADMIN_LIST_PAGE_SIZE,
    totalPages: 1,
  });

  readonly addDialogOpen = signal(false);
  readonly adminToRevoke = signal<AdminAccount | null>(null);
  readonly revoking = signal(false);
  readonly revokeErrorKey = signal<string | null>(null);
  readonly announcement = signal<Announcement | null>(null);

  readonly currentLang = toSignal(
    this.translate.onLangChange.pipe(map((event) => event.lang)),
    { initialValue: this.translate.getCurrentLang() || 'fr' },
  );

  readonly administrators = computed(() => this.pageData().items);
  readonly emptyKeys = computed(() => emptyAdministratorsKeys(this.filters().query.length > 0));
  readonly revokeParams = computed(() => {
    const target = this.adminToRevoke();
    return { name: target ? adminFullName(target) : '' };
  });

  private readonly addButton = viewChild.required<ElementRef<HTMLButtonElement>>('addButton');
  private readonly typedQueries = new Subject<string>();
  private readonly reloadCounter = signal(0);
  private readonly request = computed(() => ({
    filters: this.filters(),
    attempt: this.reloadCounter(),
  }));

  constructor() {
    this.typedQueries
      .pipe(debounceTime(ADMIN_LIST_SEARCH_DEBOUNCE_MS), distinctUntilChanged(), takeUntilDestroyed())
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

  openAddDialog(): void {
    this.announcement.set(null);
    this.addDialogOpen.set(true);
  }

  closeAddDialog(): void {
    this.addDialogOpen.set(false);
    this.addButton().nativeElement.focus();
  }

  onAdminAdded(account: AdminAccount): void {
    this.closeAddDialog();
    this.announcement.set({
      key: 'admin.administrators.addDialog.success',
      params: { name: adminFullName(account) },
    });
    this.retry();
  }

  askRevoke(account: AdminAccount): void {
    this.announcement.set(null);
    this.revokeErrorKey.set(null);
    this.adminToRevoke.set(account);
  }

  cancelRevoke(): void {
    this.adminToRevoke.set(null);
    this.revokeErrorKey.set(null);
  }

  confirmRevoke(): void {
    const target = this.adminToRevoke();
    if (!target || this.revoking()) {
      return;
    }

    this.revoking.set(true);
    this.revokeErrorKey.set(null);
    this.api
      .revokeAdministrator(target.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.revoking.set(false);
          this.adminToRevoke.set(null);
          this.announcement.set({
            key: 'admin.administrators.revokeDialog.success',
            params: { name: adminFullName(target) },
          });
          this.retry();
        },
        error: (error: unknown) => {
          this.revoking.set(false);
          this.revokeErrorKey.set(revokeAdminErrorKey(error));
          if (isRevokedConflict(error)) {
            this.retry();
          }
        },
      });
  }

  fullName(account: AdminAccount): string {
    return adminFullName(account);
  }

  initials(account: AdminAccount): string {
    return adminInitials(account);
  }

  formattedDate(account: AdminAccount): string | null {
    return formatAttributionDate(account.dateAttribution, this.currentLang());
  }

  isActive(account: AdminAccount): boolean {
    return isAdminActive(account);
  }

  private load(filters: AdminListFilters): Observable<LoadResult> {
    return this.api.getAdministrators(filters).pipe(
      map((page): LoadResult => ({ page })),
      catchError((error: unknown) => of<LoadResult>({ errorKey: loadAdministratorsErrorKey(error) })),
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

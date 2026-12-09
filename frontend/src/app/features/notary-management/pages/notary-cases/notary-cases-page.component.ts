import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  signal,
  TemplateRef,
  viewChild,
} from '@angular/core';

import { toSignal } from '@angular/core/rxjs-interop';

import { ActivatedRoute, Router } from '@angular/router';

import { TranslatePipe, TranslateService } from '@ngx-translate/core';

import { map, of, startWith, Subject, switchMap } from 'rxjs';
import { NotaryCasesService } from '../../data-access/notary-cases.service';

import { ManagementPageHeaderComponent } from '../../../../layout/management/management-page-header/management-page-header.component';

import { StatCardComponent } from '../../../../shared/ui/stat-card/stat-card.component';

import { SearchInputComponent } from '../../../../shared/ui/search-input/search-input.component';

import { SelectComponent, type SelectOption } from '../../../../shared/ui/select/select.component';

import { DataTableComponent } from '../../../../shared/ui/data-table/data-table.component';

import type {
  DataTableColumn,
  DataTableCellContext,
} from '../../../../shared/ui/data-table/data-table.model';

import { PaginationComponent } from '../../../../shared/ui/pagination/pagination.component';

import type { PaginationState } from '../../../../shared/ui/pagination/pagination.model';

import { AvatarComponent } from '../../../../shared/ui/avatar/avatar.component';

import { StatusBadgeComponent } from '../../../../shared/ui/status-badge/status-badge.component';

import { ActionButtonComponent } from '../../../../shared/ui/action-button/action-button.component';

import { AlertComponent } from '../../../../shared/ui/alert/alert.component';

import type {
  NotaryCaseListItem,
  NotaryCaseTransactionFilter,
  NotaryCaseDocumentFilter,
  NotaryCaseSort,
  NotaryCasesState,
} from '../../models/notary-cases.model';

import { paginateNotaryItems } from '../../utils/notary-pagination.util';

import { fullPersonName } from '../notary-dashboard/notary-dashboard-view';

import {
  NOTARY_CASES_KEYS,
  NOTARY_CASES_ICONS,
  NOTARY_CASES_PAGE_SIZE,
  NOTARY_CASES_DEFAULT_SORT,
  NOTARY_CASE_TRANSACTION_OPTIONS,
  NOTARY_CASE_DOCUMENT_OPTIONS,
  NOTARY_CASE_SORT_OPTIONS,
  notaryCaseStatCards,
  casePropertyLocation,
  accessibleNotaryCases,
  filterNotaryCases,
  sortNotaryCases,
} from './notary-cases-view';

@Component({
  selector: 'app-notary-cases-page',

  standalone: true,
  providers: [NotaryCasesService],

  imports: [
    TranslatePipe,
    ManagementPageHeaderComponent,
    StatCardComponent,
    SearchInputComponent,
    SelectComponent,
    DataTableComponent,
    PaginationComponent,
    AvatarComponent,
    StatusBadgeComponent,
    ActionButtonComponent,
    AlertComponent,
  ],

  templateUrl: './notary-cases-page.component.html',

  styleUrl: './notary-cases-page.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotaryCasesPageComponent {
  private readonly route = inject(ActivatedRoute);

  private readonly router = inject(Router);

  private readonly translate = inject(TranslateService);

  readonly keys = NOTARY_CASES_KEYS;

  readonly icons = NOTARY_CASES_ICONS;

  // ==========================================
  // MODE APERÇU
  // ==========================================

  readonly isPreview = this.route.parent?.snapshot.data['preview'] === true;

  // ==========================================
  // FORMATAGE
  // ==========================================

  readonly fullName = fullPersonName;

  readonly propertyLocation = casePropertyLocation;

  // ==========================================
  // ÉTAT DE LA PAGE
  // ==========================================

  private readonly caseService = inject(NotaryCasesService);
  private readonly reload = new Subject<void>();
  readonly state = toSignal(this.reload.pipe(startWith(undefined), switchMap(() => this.isPreview ? of<NotaryCasesState>({ status: 'unavailable' }) : this.caseService.getCases())), { initialValue: { status: 'unavailable' } as NotaryCasesState });

  readonly effectiveState = computed<NotaryCasesState>(() =>
    this.isPreview ? { status: 'unavailable' } : this.state(),
  );

  readonly data = computed(() => {
    const state = this.effectiveState();

    return state.status === 'loaded' ? state.data : null;
  });

  readonly isLoading = computed(() => this.effectiveState().status === 'loading');

  readonly isLoaded = computed(() => this.effectiveState().status === 'loaded');

  readonly errorKey = computed(() => {
    const state = this.effectiveState();

    return state.status === 'error' ? state.errorKey : null;
  });

  // ==========================================
  // STATISTIQUES
  // ==========================================

  readonly statCards = computed(() => notaryCaseStatCards(this.data()?.counts ?? null));

  // ==========================================
  // DOSSIERS ACCESSIBLES
  // ==========================================

  readonly cases = computed(() => accessibleNotaryCases(this.data()?.cases ?? []));

  // ==========================================
  // RECHERCHE ET FILTRES
  // ==========================================

  readonly search = signal('');

  readonly selectedTransaction = signal<NotaryCaseTransactionFilter>('all');

  readonly selectedDocuments = signal<NotaryCaseDocumentFilter>('all');

  readonly selectedSort = signal<NotaryCaseSort>(NOTARY_CASES_DEFAULT_SORT);

  readonly filteredCases = computed(() =>
    filterNotaryCases(
      this.cases(),

      {
        search: this.search(),

        transaction: this.selectedTransaction(),

        documents: this.selectedDocuments(),
      },
    ),
  );

  readonly sortedCases = computed(() =>
    sortNotaryCases(
      this.filteredCases(),

      this.selectedSort(),
    ),
  );

  changeSearch(value: string): void {
    this.search.set(value);

    this.requestedPage.set(1);
  }

  changeTransaction(value: NotaryCaseTransactionFilter): void {
    if (!NOTARY_CASE_TRANSACTION_OPTIONS.includes(value)) {
      return;
    }

    this.selectedTransaction.set(value);

    this.requestedPage.set(1);
  }

  changeDocuments(value: NotaryCaseDocumentFilter): void {
    if (!NOTARY_CASE_DOCUMENT_OPTIONS.includes(value)) {
      return;
    }

    this.selectedDocuments.set(value);

    this.requestedPage.set(1);
  }

  changeSort(value: NotaryCaseSort): void {
    if (!NOTARY_CASE_SORT_OPTIONS.includes(value)) {
      return;
    }

    this.selectedSort.set(value);

    this.requestedPage.set(1);
  }

  // ==========================================
  // OPTIONS TRADUITES DES SÉLECTEURS
  // ==========================================

  private createOptions<T extends string>(
    values: readonly T[],

    prefix: string,
  ) {
    const translationKeys = values.map((value) => `${prefix}.${value}`);

    const buildOptions = (): readonly SelectOption<T>[] =>
      values.map((value) => ({
        value,

        label: String(this.translate.instant(`${prefix}.${value}`)),
      }));

    return toSignal(this.translate.stream(translationKeys).pipe(map(() => buildOptions())), {
      initialValue: buildOptions(),
    });
  }

  readonly transactionOptions = this.createOptions(
    NOTARY_CASE_TRANSACTION_OPTIONS,

    `${this.keys}.transaction`,
  );

  readonly documentOptions = this.createOptions(
    NOTARY_CASE_DOCUMENT_OPTIONS,

    `${this.keys}.documentFilter`,
  );

  readonly sortOptions = this.createOptions(
    NOTARY_CASE_SORT_OPTIONS,

    `${this.keys}.sort`,
  );

  // ==========================================
  // PAGINATION
  // ==========================================

  readonly requestedPage = signal(1);

  readonly page = computed(() =>
    paginateNotaryItems(
      this.sortedCases(),

      this.requestedPage(),

      NOTARY_CASES_PAGE_SIZE,

      NOTARY_CASES_PAGE_SIZE,
    ),
  );

  changePage(state: PaginationState): void {
    if (!Number.isSafeInteger(state.page) || state.page < 1 || state.page > this.page().pageCount) {
      return;
    }

    this.requestedPage.set(state.page);
  }

  // ==========================================
  // RÉINITIALISATION
  // ==========================================

  readonly hasActiveFilters = computed(
    () =>
      this.search().trim().length > 0 ||
      this.selectedTransaction() !== 'all' ||
      this.selectedDocuments() !== 'all' ||
      this.selectedSort() !== NOTARY_CASES_DEFAULT_SORT,
  );

  resetFilters(): void {
    this.search.set('');

    this.selectedTransaction.set('all');

    this.selectedDocuments.set('all');

    this.selectedSort.set(NOTARY_CASES_DEFAULT_SORT);

    this.requestedPage.set(1);
  }

  // ==========================================
  // ÉTATS DU TABLEAU
  // ==========================================

  readonly emptyTitleKey = computed(() => {
    switch (this.effectiveState().status) {
      case 'error':
        return `${this.keys}.errorTitle`;

      case 'loaded':
        return this.cases().length === 0
          ? `${this.keys}.empty.title`
          : `${this.keys}.empty.noResults`;

      default:
        return `${this.keys}.unavailableTitle`;
    }
  });

  readonly emptyDescriptionKey = computed<string | null>(() => {
    switch (this.effectiveState().status) {
      case 'error':
        return null;

      case 'loaded':
        return this.cases().length === 0
          ? `${this.keys}.empty.description`
          : `${this.keys}.empty.noResultsDescription`;

      default:
        return `${this.keys}.unavailableDescription`;
    }
  });

  // ==========================================
  // IDENTIFIANT DES LIGNES
  // ==========================================

  readonly rowKey = (item: NotaryCaseListItem): string => item.id;

  // ==========================================
  // TEMPLATES DES CELLULES
  // ==========================================

  private readonly referenceCell =
    viewChild<TemplateRef<DataTableCellContext<NotaryCaseListItem>>>('referenceCell');

  private readonly clientCell =
    viewChild<TemplateRef<DataTableCellContext<NotaryCaseListItem>>>('clientCell');

  private readonly propertyCell =
    viewChild<TemplateRef<DataTableCellContext<NotaryCaseListItem>>>('propertyCell');

  private readonly transactionCell =
    viewChild<TemplateRef<DataTableCellContext<NotaryCaseListItem>>>('transactionCell');

  private readonly documentsCell =
    viewChild<TemplateRef<DataTableCellContext<NotaryCaseListItem>>>('documentsCell');

  private readonly actionsCell =
    viewChild<TemplateRef<DataTableCellContext<NotaryCaseListItem>>>('actionsCell');

  // ==========================================
  // COLONNES DU TABLEAU
  // ==========================================

  readonly columns = computed<readonly DataTableColumn<NotaryCaseListItem>[]>(() => [
    {
      id: 'reference',

      labelKey: `${this.keys}.table.reference`,

      template: this.referenceCell() ?? null,
    },
    {
      id: 'client',

      labelKey: `${this.keys}.table.client`,

      template: this.clientCell() ?? null,
    },
    {
      id: 'property',

      labelKey: `${this.keys}.table.property`,

      template: this.propertyCell() ?? null,
    },
    {
      id: 'transaction',

      labelKey: `${this.keys}.table.transaction`,

      align: 'center',

      template: this.transactionCell() ?? null,
    },
    {
      id: 'documents',

      labelKey: `${this.keys}.table.documents`,

      align: 'center',

      template: this.documentsCell() ?? null,
    },
    {
      id: 'actions',

      labelKey: `${this.keys}.table.actions`,

      align: 'center',

      template: this.actionsCell() ?? null,
    },
  ]);

  // ==========================================
  // NOUVELLE TENTATIVE DE CHARGEMENT
  // ==========================================

  readonly retryAvailable = computed(() => !this.isPreview);


  retry(): void {
    if (!this.isPreview && this.retryAvailable() && !this.isLoading()) {
      this.reload.next();
    }
  }

  // ==========================================
  // NAVIGATION VERS LE DÉTAIL DU DOSSIER
  // ==========================================

  openCase(caseId: string): void {
    if (this.isPreview || !this.cases().some((item) => item.id === caseId)) {
      return;
    }

    void this.router.navigate(['/notary/cases/detail'], {
      queryParams: {
        case: caseId,
      },
    });
  }
}

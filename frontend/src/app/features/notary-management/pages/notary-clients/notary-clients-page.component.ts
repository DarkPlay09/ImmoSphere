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
  NotaryClientListItem,
  NotaryClientSort,
  NotaryClientsState,
} from '../../models/notary-clients.model';

import { fullPersonName } from '../notary-dashboard/notary-dashboard-view';

import {
  NOTARY_CLIENTS_KEYS,
  NOTARY_CLIENTS_PAGE_SIZE,
  NOTARY_CLIENTS_DEFAULT_SORT,
  NOTARY_CLIENT_SORT_OPTIONS,
  notaryClientStatCards,
  filterNotaryClients,
  sortNotaryClients,
  paginateNotaryClients,
  formatClientAssociationDate,
} from './notary-clients-view';

@Component({
  selector: 'app-notary-clients-page',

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

  templateUrl: './notary-clients-page.component.html',

  styleUrl: './notary-clients-page.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotaryClientsPageComponent {
  private readonly route = inject(ActivatedRoute);

  private readonly router = inject(Router);

  private readonly translate = inject(TranslateService);

  readonly keys = NOTARY_CLIENTS_KEYS;

  // ==========================================
  // MODE APERÇU
  // ==========================================

  readonly isPreview = this.route.parent?.snapshot.data['preview'] === true;

  // ==========================================
  // LANGUE ET FORMATAGE
  // ==========================================

  readonly language = toSignal(this.translate.onLangChange.pipe(map((event) => event.lang)), {
    initialValue: this.translate.getCurrentLang() || 'fr',
  });

  readonly locale = computed(() => {
    switch (this.language()) {
      case 'en':
        return 'en-GB';

      case 'nl':
        return 'nl-BE';

      case 'de':
        return 'de-BE';

      default:
        return 'fr-BE';
    }
  });

  readonly fullName = fullPersonName;

  readonly associationDate = (value: string | null): string =>
    formatClientAssociationDate(
      value,

      this.locale(),
    );

  // ==========================================
  // ÉTAT DE LA PAGE
  // ==========================================

  private readonly caseService = inject(NotaryCasesService);
  private readonly reload = new Subject<void>();
  retry(): void { this.reload.next(); }

  readonly state = toSignal(this.reload.pipe(startWith(undefined), switchMap(() => this.isPreview ? of<NotaryClientsState>({ status: 'unavailable' }) : this.caseService.getClients())), { initialValue: { status: 'unavailable' } as NotaryClientsState });

  readonly effectiveState = computed<NotaryClientsState>(() =>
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

  readonly statCards = computed(() => notaryClientStatCards(this.data()?.counts ?? null));

  // ==========================================
  // RECHERCHE
  // ==========================================

  readonly search = signal('');

  readonly clients = computed(() => this.data()?.clients ?? []);

  readonly filteredClients = computed(() =>
    filterNotaryClients(
      this.clients(),

      this.search(),
    ),
  );

  changeSearch(value: string): void {
    this.search.set(value);

    this.requestedPage.set(1);
  }

  // ==========================================
  // TRI
  // ==========================================

  readonly selectedSort = signal<NotaryClientSort>(NOTARY_CLIENTS_DEFAULT_SORT);

  readonly sortOptions = toSignal(
    this.translate.stream(NOTARY_CLIENT_SORT_OPTIONS.map((option) => option.labelKey)).pipe(
      map((labels): readonly SelectOption<NotaryClientSort>[] =>
        NOTARY_CLIENT_SORT_OPTIONS.map((option) => ({
          value: option.value,

          label: labels[option.labelKey] ?? option.labelKey,
        })),
      ),
    ),
    {
      initialValue: NOTARY_CLIENT_SORT_OPTIONS.map((option) => ({
        value: option.value,

        label: option.labelKey,
      })),
    },
  );

  readonly sortedClients = computed(() =>
    sortNotaryClients(
      this.filteredClients(),

      this.selectedSort(),

      this.locale(),
    ),
  );

  changeSort(value: NotaryClientSort): void {
    if (!NOTARY_CLIENT_SORT_OPTIONS.some((option) => option.value === value)) {
      return;
    }

    this.selectedSort.set(value);

    this.requestedPage.set(1);
  }

  // ==========================================
  // PAGINATION
  // ==========================================

  readonly requestedPage = signal(1);

  readonly page = computed(() =>
    paginateNotaryClients(
      this.sortedClients(),

      this.requestedPage(),

      NOTARY_CLIENTS_PAGE_SIZE,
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
    () => this.search().trim().length > 0 || this.selectedSort() !== NOTARY_CLIENTS_DEFAULT_SORT,
  );

  resetFilters(): void {
    this.search.set('');

    this.selectedSort.set(NOTARY_CLIENTS_DEFAULT_SORT);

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
        return this.clients().length === 0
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
        return this.clients().length === 0
          ? `${this.keys}.empty.description`
          : `${this.keys}.empty.noResultsDescription`;

      default:
        return `${this.keys}.unavailableDescription`;
    }
  });

  // ==========================================
  // IDENTIFIANT DES LIGNES
  // ==========================================

  readonly rowKey = (client: NotaryClientListItem): string => client.id;

  // ==========================================
  // TEMPLATES DES CELLULES
  // ==========================================

  private readonly identityCell =
    viewChild<TemplateRef<DataTableCellContext<NotaryClientListItem>>>('identityCell');

  private readonly contactCell =
    viewChild<TemplateRef<DataTableCellContext<NotaryClientListItem>>>('contactCell');

  private readonly casesCell =
    viewChild<TemplateRef<DataTableCellContext<NotaryClientListItem>>>('casesCell');

  private readonly actionsCell =
    viewChild<TemplateRef<DataTableCellContext<NotaryClientListItem>>>('actionsCell');

  // ==========================================
  // COLONNES DU TABLEAU
  // ==========================================

  readonly columns = computed<readonly DataTableColumn<NotaryClientListItem>[]>(() => [
    {
      id: 'identity',

      labelKey: `${this.keys}.table.client`,

      template: this.identityCell() ?? null,
    },
    {
      id: 'contact',

      labelKey: `${this.keys}.table.contact`,

      template: this.contactCell() ?? null,
    },
    {
      id: 'cases',

      labelKey: `${this.keys}.table.cases`,

      align: 'center',

      template: this.casesCell() ?? null,
    },
    {
      id: 'associatedAt',

      labelKey: `${this.keys}.table.associatedAt`,

      align: 'center',

      value: (client) => this.associationDate(client.associatedAt),
    },
    {
      id: 'actions',

      labelKey: `${this.keys}.table.actions`,

      align: 'center',

      template: this.actionsCell() ?? null,
    },
  ]);

  // ==========================================
  // NAVIGATION VERS LA FICHE CLIENT
  // ==========================================

  openClient(clientId: string): void {
    if (this.isPreview || !this.clients().some((client) => client.id === clientId)) {
      return;
    }

    void this.router.navigate(['/notary/clients/detail'], {
      queryParams: {
        client: clientId,
      },
    });
  }
}

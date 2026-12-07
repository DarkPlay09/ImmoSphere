import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  output,
  signal,
} from '@angular/core';

import { toSignal } from '@angular/core/rxjs-interop';

import { TranslatePipe, TranslateService } from '@ngx-translate/core';

import { map } from 'rxjs';

import { ManagementPageHeaderComponent } from '../../../../layout/management/management-page-header/management-page-header.component';

import { StatCardComponent } from '../../../../shared/ui/stat-card/stat-card.component';

import { SearchInputComponent } from '../../../../shared/ui/search-input/search-input.component';

import { FilterTabsComponent } from '../../../../shared/ui/filter-tabs/filter-tabs.component';

import { AvatarComponent } from '../../../../shared/ui/avatar/avatar.component';

import { StatusBadgeComponent } from '../../../../shared/ui/status-badge/status-badge.component';

import { ActionButtonComponent } from '../../../../shared/ui/action-button/action-button.component';

import { EmptyStateComponent } from '../../../../shared/ui/empty-state/empty-state.component';

import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';

import { AlertComponent } from '../../../../shared/ui/alert/alert.component';

import { PebBadgeComponent } from '../../../../shared/properties/components/peb-badge/peb-badge.component';

import type { NotaryRequestFilter, NotaryRequestsState } from '../../models/notary-requests.model';

import {
  NOTARY_DASHBOARD_KEYS,
  associationStatusTone,
  fullPersonName,
  formatPropertyLocation,
  formatNotaryPrice,
  formatNotaryRequestDate,
} from '../notary-dashboard/notary-dashboard-view';

import {
  NOTARY_REQUESTS_KEYS,
  notaryRequestStatCards,
  notaryRequestTabs,
  filterNotaryRequests,
  canProcessNotaryRequest,
} from './notary-requests-view';

@Component({
  selector: 'app-notary-requests-page',

  standalone: true,

  imports: [
    TranslatePipe,
    ManagementPageHeaderComponent,
    StatCardComponent,
    SearchInputComponent,
    FilterTabsComponent,
    AvatarComponent,
    StatusBadgeComponent,
    ActionButtonComponent,
    EmptyStateComponent,
    LoadingStateComponent,
    AlertComponent,
    PebBadgeComponent,
  ],

  templateUrl: './notary-requests-page.component.html',

  styleUrl: './notary-requests-page.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotaryRequestsPageComponent {
  private readonly translate = inject(TranslateService);

  readonly keys = NOTARY_REQUESTS_KEYS;

  readonly sharedKeys = NOTARY_DASHBOARD_KEYS;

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

  readonly propertyLocation = formatPropertyLocation;

  readonly statusTone = associationStatusTone;

  readonly canProcess = canProcessNotaryRequest;

  readonly price = (value: number | null): string => formatNotaryPrice(value, this.locale());

  readonly requestDate = (value: string): string => formatNotaryRequestDate(value, this.locale());

  // ==========================================
  // ÉTAT DE LA PAGE
  // ==========================================

  readonly state = input<NotaryRequestsState>({
    status: 'unavailable',
  });

  readonly data = computed(() => {
    const state = this.state();

    return state.status === 'loaded' ? state.data : null;
  });

  readonly isLoading = computed(() => this.state().status === 'loading');

  readonly isLoaded = computed(() => this.state().status === 'loaded');

  readonly errorKey = computed(() => {
    const state = this.state();

    return state.status === 'error' ? state.errorKey : null;
  });

  // ==========================================
  // STATISTIQUES
  // ==========================================

  readonly counts = computed(() => this.data()?.counts ?? null);

  readonly statCards = computed(() => notaryRequestStatCards(this.counts()));

  // ==========================================
  // RECHERCHE ET FILTRES
  // ==========================================

  readonly search = signal('');

  readonly selectedFilter = signal<NotaryRequestFilter>('pending');

  readonly tabs = computed(() => notaryRequestTabs(this.counts()));

  readonly requests = computed(() => this.data()?.requests ?? []);

  readonly filteredRequests = computed(() =>
    filterNotaryRequests(this.requests(), this.selectedFilter(), this.search()),
  );

  readonly hasActiveFilters = computed(
    () => this.search().trim().length > 0 || this.selectedFilter() !== 'all',
  );

  selectFilter(value: string | null): void {
    switch (value) {
      case 'all':
      case 'pending':
      case 'accepted':
      case 'refused':
        this.selectedFilter.set(value);

        break;
    }
  }

  resetFilters(): void {
    this.search.set('');

    this.selectedFilter.set('all');
  }

  // ==========================================
  // CHARGEMENT ET ERREURS
  // ==========================================

  readonly retryAvailable = input(false);

  readonly retryRequested = output<void>();

  retry(): void {
    if (this.retryAvailable() && !this.isLoading()) {
      this.retryRequested.emit();
    }
  }
}

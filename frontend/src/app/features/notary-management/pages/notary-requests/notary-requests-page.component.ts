import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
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

import { ConfirmDialogComponent } from '../../../../shared/ui/confirm-dialog/confirm-dialog.component';

import type {
  NotaryRequestDecision,
  NotaryRequestDecisionAction,
  NotaryRequestDecisionCommand,
  NotaryRequestDecisionState,
} from '../../models/notary-request-decision.model';

import type {
  NotaryRequestFilter,
  NotaryRequestsState,
  NotaryRequestListItem,
} from '../../models/notary-requests.model';

import { ActivatedRoute, Router } from '@angular/router';

import { NotaryRequestDrawerComponent } from '../../components/notary-request-drawer/notary-request-drawer.component';

import { NotaryRequestsService } from '../../data-access/notary-requests.service';

import type { NotaryRequestDetailState } from '../../models/notary-request-detail.model';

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
    NotaryRequestDrawerComponent,
    ConfirmDialogComponent,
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
  // SERVICES DE NAVIGATION
  // ==========================================

  private readonly router = inject(Router);

  private readonly route = inject(ActivatedRoute);

  // ==========================================
  // ÉTAT DE LA PAGE
  // ==========================================

  private readonly requestsService = inject(NotaryRequestsService);

  readonly previewState = input<NotaryRequestsState>({ status: 'unavailable' }, { alias: 'state' });

  readonly state = computed(() => this.isPreview ? this.previewState() : this.requestsService.state());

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

  readonly selectedFilter = signal<NotaryRequestFilter>('all');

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

  readonly retryAvailable = computed(() => !this.isPreview);

  readonly retryRequested = output<void>();

  retry(): void {
    if (this.retryAvailable() && !this.isLoading()) {
      this.requestsService.load();
      this.retryRequested.emit();
    }
  }

  // ==========================================
  // MODE APERÇU
  // ==========================================

  readonly isPreview = this.route.parent?.snapshot.data['preview'] === true;

  // ==========================================
  // PARAMÈTRES DE NAVIGATION
  // ==========================================

  private readonly queryParams = toSignal(this.route.queryParamMap, {
    initialValue: this.route.snapshot.queryParamMap,
  });

  readonly selectedRequestId = computed(() => {
    if (this.isPreview) {
      return null;
    }

    return this.queryParams().get('request')?.trim() || null;
  });

  readonly drawerOpen = computed(() => {
    if (this.isPreview) {
      return this.queryParams().get('previewDrawer') === '1';
    }

    return this.selectedRequestId() !== null;
  });

  // ==========================================
  // DEMANDE SÉLECTIONNÉE
  // ==========================================

  readonly selectedRequest = computed(() => {
    const id = this.selectedRequestId();

    if (!id) {
      return null;
    }

    return this.requests().find((request) => request.id === id) ?? null;
  });

  // ==========================================
  // ÉTAT DU DÉTAIL
  // ==========================================

  readonly requestDetailState = input<NotaryRequestDetailState>({
    status: 'unavailable',
  });

  readonly selectedDetailState = computed<NotaryRequestDetailState>(() => {
    const id = this.selectedRequestId();

    const state = this.requestDetailState();

    if (!id) {
      return { status: 'unavailable' };
    }

    if (state.status === 'loaded' && state.detail.id === id) {
      return state;
    }

    if ((state.status === 'loading' || state.status === 'error') && state.requestId === id) {
      return state;
    }

    return { status: 'unavailable' };
  });

  // ==========================================
  // OUVERTURE DU DRAWER
  // ==========================================

  openRequest(request: NotaryRequestListItem): void {
    if (this.isPreview) {
      return;
    }

    void this.router.navigate([], {
      relativeTo: this.route,

      queryParams: {
        request: request.id,

        previewDrawer: null,
      },

      queryParamsHandling: 'merge',
    });
  }

  // ==========================================
  // FERMETURE DU DRAWER
  // ==========================================

  closeDrawer(): void {
    void this.router.navigate([], {
      relativeTo: this.route,

      queryParams: {
        request: null,

        previewDrawer: null,
      },

      queryParamsHandling: 'merge',

      replaceUrl: true,
    });
  }

  // ==========================================
  // CONFIGURATION DU TRAITEMENT
  // ==========================================

  readonly decisionAvailable = input(false);

  readonly decisionState = input<NotaryRequestDecisionState>({
    status: 'idle',
  });

  readonly decisionRequested = output<NotaryRequestDecisionCommand>();

  // ==========================================
  // CONFIRMATION SÉLECTIONNÉE
  // ==========================================

  readonly decision = signal<NotaryRequestDecision | null>(null);

  private readonly activeCommand = signal<NotaryRequestDecisionCommand | null>(null);

  private nextOperationId = 0;

  // ==========================================
  // RÉSULTAT DU TRAITEMENT
  // ==========================================

  readonly decisionResult = computed(() => {
    const command = this.activeCommand();

    const state = this.decisionState();

    if (!command || state.status === 'idle' || state.operationId !== command.operationId) {
      return null;
    }

    return state;
  });

  readonly decisionBusy = computed(() => {
    if (!this.activeCommand()) {
      return false;
    }

    const result = this.decisionResult();

    return result === null || result.status === 'submitting';
  });

  readonly decisionErrorKey = computed(() => {
    const result = this.decisionResult();

    return result?.status === 'error' ? result.errorKey : null;
  });

  // ==========================================
  // VÉRIFICATION DE LA DEMANDE
  // ==========================================

  private resolveDecisionRequest(requestId: string): NotaryRequestListItem | null {
    const detailState = this.selectedDetailState();

    if (detailState.status === 'loaded' && detailState.detail.id === requestId) {
      return detailState.detail;
    }

    return this.requests().find((request) => request.id === requestId) ?? null;
  }

  readonly canConfirmDecision = computed(() => {
    const decision = this.decision();

    if (
      !decision ||
      !decision.requestId ||
      this.isPreview ||
      !this.decisionAvailable() ||
      this.decisionBusy() ||
      this.decisionResult()?.status === 'succeeded'
    ) {
      return false;
    }

    const request = this.resolveDecisionRequest(decision.requestId);

    return request !== null && canProcessNotaryRequest(request.status);
  });

  // ==========================================
  // OUVERTURE DE LA CONFIRMATION
  // ==========================================

  openDecision(
    action: NotaryRequestDecisionAction,

    requestId: string | null,
  ): void {
    if (this.decision() || this.decisionBusy()) {
      return;
    }

    if (this.isPreview) {
      this.activeCommand.set(null);

      this.decision.set({
        requestId: null,

        action,
      });

      return;
    }

    if (!requestId) {
      return;
    }

    const request = this.resolveDecisionRequest(requestId);

    if (!request || !canProcessNotaryRequest(request.status)) {
      return;
    }

    this.activeCommand.set(null);

    this.decision.set({
      requestId,

      action,
    });
  }

  onDrawerDecision(action: NotaryRequestDecisionAction): void {
    this.openDecision(
      action,

      this.selectedRequestId(),
    );
  }

  // ==========================================
  // ANNULATION
  // ==========================================

  closeDecision(): void {
    if (this.decisionBusy()) {
      return;
    }

    this.decision.set(null);

    this.activeCommand.set(null);
  }

  // ==========================================
  // CONFIRMATION DU TRAITEMENT
  // ==========================================

  confirmDecision(): void {
    const decision = this.decision();

    if (!this.canConfirmDecision() || !decision?.requestId) {
      return;
    }

    const command: NotaryRequestDecisionCommand = {
      operationId: ++this.nextOperationId,

      requestId: decision.requestId,

      action: decision.action,
    };

    this.activeCommand.set(command);

    this.decisionRequested.emit(command);
  }

  // ==========================================
  // FINALISATION APRÈS RÉPONSE DU SERVICE
  // ==========================================

  constructor() {
    effect(() => {
      const result = this.decisionResult();

      const command = this.activeCommand();

      if (result?.status !== 'succeeded' || !command) {
        return;
      }

      const shouldCloseDrawer = this.selectedRequestId() === command.requestId;

      this.decision.set(null);

      this.activeCommand.set(null);

      if (shouldCloseDrawer) {
        this.closeDrawer();
      }
    });
  }
}

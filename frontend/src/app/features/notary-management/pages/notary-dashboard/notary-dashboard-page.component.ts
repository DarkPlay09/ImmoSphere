import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  signal,
  TemplateRef,
  viewChild,
} from '@angular/core';

import { ActivatedRoute, RouterLink } from '@angular/router';

import { NgTemplateOutlet } from '@angular/common';

import { toObservable, toSignal } from '@angular/core/rxjs-interop';

import { TranslatePipe, TranslateService } from '@ngx-translate/core';

import { map, switchMap } from 'rxjs';

import { ManagementPageHeaderComponent } from '../../../../layout/management/management-page-header/management-page-header.component';

import { StatCardComponent } from '../../../../shared/ui/stat-card/stat-card.component';

import { SectionCardComponent } from '../../../../shared/ui/section-card/section-card.component';

import { EmptyStateComponent } from '../../../../shared/ui/empty-state/empty-state.component';

import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';

import { AlertComponent } from '../../../../shared/ui/alert/alert.component';

import { AvatarComponent } from '../../../../shared/ui/avatar/avatar.component';

import { StatusBadgeComponent } from '../../../../shared/ui/status-badge/status-badge.component';

import { DataTableComponent } from '../../../../shared/ui/data-table/data-table.component';

import type {
  DataTableColumn,
  DataTableCellContext,
} from '../../../../shared/ui/data-table/data-table.model';

import { NotaryRequestDrawerComponent } from '../../components/notary-request-drawer/notary-request-drawer.component';
import { ConfirmDialogComponent } from '../../../../shared/ui/confirm-dialog/confirm-dialog.component';
import type { NotaryRequestDetailState } from '../../models/notary-request-detail.model';
import type { NotaryRequestDecisionAction, NotaryRequestDecisionCommand, NotaryRequestDecision } from '../../models/notary-request-decision.model';
import { NotaryRequestsService } from '../../data-access/notary-requests.service';

import type { NotaryDashboardState } from '../../models/notary-dashboard.model';

import type { NotaryCaseSummary } from '../../models/notary-case.model';

import {
  NOTARY_DASHBOARD_KEYS,
  notaryDashboardStatCards,
  associationStatusTone,
  fullPersonName,
  formatPropertyLocation,
  formatNotaryPrice,
  formatNotaryRequestDate,
  formatDocumentSize,
  formatDocumentType,
} from './notary-dashboard-view';

@Component({
  selector: 'app-notary-dashboard-page',

  standalone: true,

  imports: [
    NgTemplateOutlet,
    TranslatePipe,
    ManagementPageHeaderComponent,
    StatCardComponent,
    SectionCardComponent,
    EmptyStateComponent,
    LoadingStateComponent,
    AlertComponent,
    AvatarComponent,
    StatusBadgeComponent,
    DataTableComponent,
    RouterLink,
    NotaryRequestDrawerComponent,
    ConfirmDialogComponent,
  ],

  templateUrl: './notary-dashboard-page.component.html',

  styleUrl: './notary-dashboard-page.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotaryDashboardPageComponent {
  private readonly translate = inject(TranslateService);

  private readonly route = inject(ActivatedRoute);

  private readonly requestsService = inject(NotaryRequestsService);

  readonly requestsState = this.requestsService.state;

  // ==========================================
  // NAVIGATION
  // ==========================================

  readonly isPreview = this.route.parent?.snapshot.data['preview'] === true;

  readonly requestsRoute = this.isPreview ? '/__preview/notary/requests' : '/notary/requests';

  readonly clientsRoute = this.isPreview ? '/__preview/notary/clients' : '/notary/clients';

  readonly casesRoute =
    this.route.parent?.snapshot.data['preview'] === true
      ? '/__preview/notary/cases'
      : '/notary/cases';

  readonly keys = NOTARY_DASHBOARD_KEYS;

  // ==========================================
  // LANGUE ET FORMATAGE
  // ==========================================

  readonly language = toSignal(this.translate.onLangChange.pipe(map((event) => event.lang)), {
    initialValue: this.translate.getCurrentLang() || 'fr',
  });

  readonly locale = computed(() => {
    switch (this.language()) {
      case 'nl':
        return 'nl-BE';

      case 'de':
        return 'de-BE';

      case 'en':
        return 'en-GB';

      default:
        return 'fr-BE';
    }
  });

  readonly fullName = fullPersonName;

  readonly propertyLocation = formatPropertyLocation;

  readonly statusTone = associationStatusTone;

  readonly documentType = formatDocumentType;

  readonly price = (value: number | null): string => formatNotaryPrice(value, this.locale());

  readonly requestDate = (value: string): string => formatNotaryRequestDate(value, this.locale());

  readonly documentSize = (value: number | null): string =>
    formatDocumentSize(value, this.locale());

  // ==========================================
  // ÉTAT DU TABLEAU DE BORD
  // ==========================================

  private readonly dashboardState = signal<NotaryDashboardState>({
    status: 'unavailable',
  });

  readonly state = this.dashboardState.asReadonly();

  readonly dashboard = computed(() => {
    const state = this.state();

    return state.status === 'loaded' ? state.dashboard : null;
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

  readonly statCards = computed(() => notaryDashboardStatCards(this.dashboard()?.counts ?? null)
    .map((card) => card.id === 'pendingRequests'
      ? { ...card, value: this.requestsService.pendingCount() }
      : card));

  // ==========================================
  // DEMANDES D'ASSOCIATION
  // ==========================================

  readonly pendingRequests = computed(() =>
    (this.requestsService.data()?.requests ?? []).filter((request) => request.status === 'pending'));

  readonly pendingRequestCount = this.requestsService.pendingCount;

  readonly isPreview = this.route.parent?.snapshot.data['preview'] === true;
  readonly requestKeys = 'notaryManagement.requests';
  readonly selectedRequestId = signal<string | null>(null);
  readonly selectedRequest = computed(() => (this.requestsService.data()?.requests ?? []).find(
    (request) => request.id === this.selectedRequestId(),
  ) ?? null);
  private readonly detailState = toSignal(
    toObservable(this.selectedRequestId).pipe(switchMap((id) => this.requestsService.getDetail(id))),
    { initialValue: { status: 'unavailable' } as NotaryRequestDetailState },
  );
  readonly selectedDetailState = computed<NotaryRequestDetailState>(() => {
    const state = this.detailState();
    const id = this.selectedRequestId();
    if (state.status === 'loaded' && state.detail.id === id) {
      const current = this.selectedRequest();
      return current && current.status !== 'pending'
        ? { status: 'loaded', detail: { ...state.detail, status: current.status } }
        : state;
    }
    if ((state.status === 'loading' || state.status === 'error') && state.requestId === id) return state;
    return { status: 'unavailable' };
  });

  readonly decision = signal<NotaryRequestDecision | null>(null);
  private readonly activeCommand = signal<NotaryRequestDecisionCommand | null>(null);
  readonly decisionBusy = this.requestsService.decisionBusy;
  readonly decisionResult = computed(() => {
    const command = this.activeCommand();
    const state = this.requestsService.decisionState();
    return command && state.status !== 'idle' && state.operationId === command.operationId ? state : null;
  });
  readonly decisionErrorKey = computed(() => {
    const result = this.decisionResult();
    return result?.status === 'error' ? result.errorKey : null;
  });
  readonly canConfirmDecision = computed(() => !this.isPreview && !this.decisionBusy()
    && this.requestsState().status === 'loaded' && this.pendingRequests().some(
      (request) => request.id === this.decision()?.requestId,
    ));

  openRequest(requestId: string): void {
    if (!this.isPreview) this.selectedRequestId.set(requestId);
  }

  closeDrawer(): void {
    this.selectedRequestId.set(null);
  }

  openDecision(action: NotaryRequestDecisionAction, requestId: string | null): void {
    if (this.isPreview || this.decisionBusy() || this.decision() || !requestId
      || !this.pendingRequests().some((request) => request.id === requestId)) return;
    this.activeCommand.set(null);
    this.decision.set({ action, requestId });
  }

  closeDecision(): void {
    if (this.decisionBusy()) return;
    this.decision.set(null);
    this.activeCommand.set(null);
  }

  confirmDecision(): void {
    const decision = this.decision();
    if (!decision?.requestId || !this.canConfirmDecision()) return;
    const command = {
      operationId: this.requestsService.nextOperationId(),
      requestId: decision.requestId,
      action: decision.action,
    };
    this.activeCommand.set(command);
    this.requestsService.submitDecision(command);
  }

  constructor() {
    effect(() => {
      const command = this.activeCommand();
      if (!command || this.decisionResult()?.status !== 'succeeded') return;
      this.closeDecision();
      if (this.selectedRequestId() === command.requestId) this.closeDrawer();
    });
  }

  retryRequests(): void {
    this.requestsService.load();
  }

  // ==========================================
  // CLIENTS
  // ==========================================

  readonly recentClients = computed(() => this.dashboard()?.recentClients ?? []);

  // ==========================================
  // DOCUMENTS
  // ==========================================

  readonly recentDocuments = computed(() => this.dashboard()?.recentDocuments ?? []);

  // ==========================================
  // DOSSIERS
  // ==========================================

  readonly recentCases = computed(() => this.dashboard()?.recentCases ?? []);

  readonly totalAccessibleCases = computed(() => this.dashboard()?.totalAccessibleCases ?? null);

  readonly caseRowKey = (item: NotaryCaseSummary): string => item.id;

  // ==========================================
  // TEMPLATES DU TABLEAU
  // ==========================================

  private readonly referenceCell =
    viewChild<TemplateRef<DataTableCellContext<NotaryCaseSummary>>>('referenceCell');

  private readonly propertyCell =
    viewChild<TemplateRef<DataTableCellContext<NotaryCaseSummary>>>('propertyCell');

  private readonly statusCell =
    viewChild<TemplateRef<DataTableCellContext<NotaryCaseSummary>>>('statusCell');

  private readonly documentsCell =
    viewChild<TemplateRef<DataTableCellContext<NotaryCaseSummary>>>('documentsCell');

  private readonly actionsCell =
    viewChild<TemplateRef<DataTableCellContext<NotaryCaseSummary>>>('actionsCell');

  // ==========================================
  // COLONNES DU TABLEAU
  // ==========================================

  readonly caseColumns = computed<readonly DataTableColumn<NotaryCaseSummary>[]>(() => [
    {
      id: 'reference',
      labelKey: `${this.keys}.cases.reference`,
      template: this.referenceCell() ?? null,
    },
    {
      id: 'client',
      labelKey: `${this.keys}.cases.client`,

      value: (item) => this.fullName(item.client.firstName, item.client.lastName),
    },
    {
      id: 'property',
      labelKey: `${this.keys}.cases.property`,
      template: this.propertyCell() ?? null,
    },
    {
      id: 'association',
      labelKey: `${this.keys}.cases.association`,
      template: this.statusCell() ?? null,
    },
    {
      id: 'documents',
      labelKey: `${this.keys}.cases.documents`,
      template: this.documentsCell() ?? null,
    },
    {
      id: 'actions',
      labelKey: `${this.keys}.cases.actions`,
      template: this.actionsCell() ?? null,
    },
  ]);
}

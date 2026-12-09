import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';

import { toSignal } from '@angular/core/rxjs-interop';

import { ActivatedRoute, RouterLink } from '@angular/router';

import { TranslatePipe, TranslateService } from '@ngx-translate/core';

import { map } from 'rxjs';

import { EmptyStateComponent } from '../../../../shared/ui/empty-state/empty-state.component';

import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';

import { AlertComponent } from '../../../../shared/ui/alert/alert.component';

import { ActionButtonComponent } from '../../../../shared/ui/action-button/action-button.component';

import { PebBadgeComponent } from '../../../../shared/properties/components/peb-badge/peb-badge.component';

import type {
  NotaryCaseDetailState,
  NotaryCaseDetailTab,
} from '../../models/notary-case-detail.model';

import { fullPersonName, formatNotaryPrice } from '../notary-dashboard/notary-dashboard-view';

import { formatClientAssociationDate } from '../notary-clients/notary-clients-view';

import { casePropertyLocation } from '../notary-cases/notary-cases-view';

import { NotaryCaseInformationComponent } from '../../components/notary-case-information/notary-case-information.component';

import { NotaryCasePartiesComponent } from '../../components/notary-case-parties/notary-case-parties.component';

import { NotaryCaseDocumentsComponent } from '../../components/notary-case-documents/notary-case-documents.component';

import type { NotaryCaseDocumentCommand } from '../../models/notary-case-documents.model';

import {
  NOTARY_CASE_DETAIL_KEYS,
  NOTARY_CASE_DETAIL_ICONS,
  resolveNotaryCaseTab,
  notaryCaseDetailTabs,
  resolveNotaryCaseDetailState,
} from './notary-case-detail-view';

@Component({
  selector: 'app-notary-case-detail-page',

  standalone: true,

  imports: [
    RouterLink,
    TranslatePipe,
    EmptyStateComponent,
    LoadingStateComponent,
    AlertComponent,
    ActionButtonComponent,
    PebBadgeComponent,
    NotaryCaseInformationComponent,
    NotaryCasePartiesComponent,
    NotaryCaseDocumentsComponent,
  ],

  templateUrl: './notary-case-detail-page.component.html',

  styleUrl: './notary-case-detail-page.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotaryCaseDetailPageComponent {
  private readonly route = inject(ActivatedRoute);

  private readonly translate = inject(TranslateService);

  readonly keys = NOTARY_CASE_DETAIL_KEYS;

  readonly icons = NOTARY_CASE_DETAIL_ICONS;

  // ==========================================
  // MODE APERÇU
  // ==========================================

  readonly isPreview = this.route.parent?.snapshot.data['preview'] === true;

  // ==========================================
  // NAVIGATION
  // ==========================================

  readonly casesRoute = this.isPreview ? '/__preview/notary/cases' : '/notary/cases';

  readonly detailRoute = `${this.casesRoute}/detail`;

  private readonly queryParams = toSignal(this.route.queryParamMap, {
    initialValue: this.route.snapshot.queryParamMap,
  });

  readonly caseId = computed(() =>
    this.isPreview ? null : this.queryParams().get('case')?.trim() || null,
  );

  readonly selectedTab = computed(() => resolveNotaryCaseTab(this.queryParams().get('tab')));

  tabQueryParams(tab: NotaryCaseDetailTab): Record<string, string | null> {
    return {
      case: this.caseId(),

      tab: tab === 'information' ? null : tab,
    };
  }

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

  readonly price = (value: number | null): string =>
    formatNotaryPrice(
      value,

      this.locale(),
    );

  readonly date = (value: string | null): string =>
    formatClientAssociationDate(
      value,

      this.locale(),
    );

  // ==========================================
  // ÉTAT DU DOSSIER
  // ==========================================

  readonly state = input<NotaryCaseDetailState>({
    status: 'unavailable',
  });

  readonly effectiveState = computed(() =>
    resolveNotaryCaseDetailState(
      this.state(),

      this.caseId(),

      this.isPreview,
    ),
  );

  readonly caseData = computed(() => {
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
  // INFORMATIONS COMMUNES
  // ==========================================

  readonly reference = computed(() => this.caseData()?.reference || '—');

  readonly property = computed(() => this.caseData()?.property ?? null);

  readonly propertyAddress = computed(() => {
    const property = this.property();

    if (!property) {
      return '—';
    }

    return property.address || casePropertyLocation(property);
  });

  readonly clientName = computed(() => {
    const client = this.caseData()?.client;

    return client
      ? fullPersonName(
          client.firstName,

          client.lastName,
        )
      : '—';
  });

  readonly agreementDate = computed(() =>
    this.date(this.caseData()?.expectedAgreementDate ?? null),
  );

  // ==========================================
  // NAVIGATION PAR ONGLETS
  // ==========================================

  readonly tabs = computed(() => notaryCaseDetailTabs(this.caseData()));

  readonly selectedTabLabelKey = computed(() => `${this.keys}.tabs.${this.selectedTab()}`);

  // ==========================================
  // NOUVELLE TENTATIVE DE CHARGEMENT
  // ==========================================

  readonly retryAvailable = input(false);

  readonly retryRequested = output<string>();

  retry(): void {
    const caseId = this.caseId();

    if (
      this.isPreview ||
      !caseId ||
      !this.retryAvailable() ||
      !this.errorKey() ||
      this.isLoading()
    ) {
      return;
    }

    this.retryRequested.emit(caseId);
  }

  // ==========================================
  // ACTIONS SUR LES DOCUMENTS
  // ==========================================

  readonly documentDownloadsAvailable = input(false);

  readonly documentEmailAvailable = input(false);

  readonly documentActionPending = input(false);

  readonly documentActionRequested = output<NotaryCaseDocumentCommand>();

  forwardDocumentAction(command: NotaryCaseDocumentCommand): void {
    if (
      this.isPreview ||
      !this.isLoaded() ||
      this.documentActionPending() ||
      command.caseId !== this.caseId()
    ) {
      return;
    }

    const available =
      command.action === 'download'
        ? this.documentDownloadsAvailable()
        : this.documentEmailAvailable();

    if (!available) {
      return;
    }

    const documents = this.caseData()?.documents ?? [];

    if (
      command.documentIds.length === 0 ||
      !command.documentIds.every((id) => documents.some((document) => document.id === id))
    ) {
      return;
    }

    this.documentActionRequested.emit(command);
  }
}

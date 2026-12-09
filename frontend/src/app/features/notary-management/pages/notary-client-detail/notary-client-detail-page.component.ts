import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';

import { NgTemplateOutlet } from '@angular/common';

import { toSignal } from '@angular/core/rxjs-interop';

import { ActivatedRoute, Router, RouterLink } from '@angular/router';

import { TranslatePipe, TranslateService } from '@ngx-translate/core';

import { combineLatest, distinctUntilChanged, map, of, startWith, Subject, switchMap } from 'rxjs';
import { NotaryCasesService } from '../../data-access/notary-cases.service';

import { AvatarComponent } from '../../../../shared/ui/avatar/avatar.component';

import { StatusBadgeComponent } from '../../../../shared/ui/status-badge/status-badge.component';

import { ActionButtonComponent } from '../../../../shared/ui/action-button/action-button.component';

import { EmptyStateComponent } from '../../../../shared/ui/empty-state/empty-state.component';

import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';

import { AlertComponent } from '../../../../shared/ui/alert/alert.component';

import { PebBadgeComponent } from '../../../../shared/properties/components/peb-badge/peb-badge.component';

import type {
  NotaryClientDetailState,
  NotaryClientDocumentCategory,
} from '../../models/notary-client-detail.model';

import {
  fullPersonName,
  formatNotaryPrice,
  formatNotaryRequestDate,
  formatDocumentSize,
  formatDocumentType,
} from '../notary-dashboard/notary-dashboard-view';

import { formatClientAssociationDate } from '../notary-clients/notary-clients-view';

@Component({
  selector: 'app-notary-client-detail-page',

  standalone: true,
  providers: [NotaryCasesService],

  imports: [
    NgTemplateOutlet,
    RouterLink,
    TranslatePipe,
    AvatarComponent,
    StatusBadgeComponent,
    ActionButtonComponent,
    EmptyStateComponent,
    LoadingStateComponent,
    AlertComponent,
    PebBadgeComponent,
  ],

  templateUrl: './notary-client-detail-page.component.html',

  styleUrl: './notary-client-detail-page.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotaryClientDetailPageComponent {
  private readonly route = inject(ActivatedRoute);

  private readonly router = inject(Router);

  private readonly translate = inject(TranslateService);

  readonly keys = 'notaryManagement.clients.detail';

  readonly icons = 'icons/notary-client-detail';

  // ==========================================
  // NAVIGATION
  // ==========================================

  readonly isPreview = this.route.parent?.snapshot.data['preview'] === true;

  readonly clientsRoute = this.isPreview ? '/__preview/notary/clients' : '/notary/clients';

  private readonly queryParams = toSignal(this.route.queryParamMap, {
    initialValue: this.route.snapshot.queryParamMap,
  });

  readonly clientId = computed(() =>
    this.isPreview ? null : this.queryParams().get('client')?.trim() || null,
  );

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

  readonly price = (value: number | null): string => formatNotaryPrice(value, this.locale());

  readonly date = (value: string | null): string =>
    formatClientAssociationDate(
      value,

      this.locale(),
    );

  readonly dateTime = (value: string | null): string =>
    value ? formatNotaryRequestDate(value, this.locale()) : '—';

  readonly documentSize = (value: number | null): string =>
    formatDocumentSize(value, this.locale());

  readonly documentType = formatDocumentType;

  readonly number = (value: number | null): string =>
    value === null
      ? '—'
      : new Intl.NumberFormat(this.locale(), {
          maximumFractionDigits: 2,
        }).format(value);

  // ==========================================
  // ÉTAT DE LA FICHE CLIENT
  // ==========================================

  private readonly caseService = inject(NotaryCasesService);
  private readonly reload = new Subject<void>();
  retry(): void { this.reload.next(); }

  readonly state = toSignal(combineLatest([this.route.queryParamMap.pipe(map(params => params.get('client')?.trim() || null), distinctUntilChanged()), this.reload.pipe(startWith(undefined))]).pipe(
      switchMap(([id]) => this.isPreview ? of<NotaryClientDetailState>({ status: 'unavailable' }) : this.caseService.getClient(id)),
    ), { initialValue: { status: 'unavailable' } as NotaryClientDetailState });

  readonly effectiveState = computed<NotaryClientDetailState>(() => {
    const id = this.clientId();

    const state = this.state();

    if (this.isPreview || !id) {
      return { status: 'unavailable' };
    }

    if (state.status === 'loaded' && state.data.id === id) {
      return state;
    }

    if ((state.status === 'loading' || state.status === 'error') && state.clientId === id) {
      return state;
    }

    return { status: 'unavailable' };
  });

  readonly client = computed(() => {
    const state = this.effectiveState();

    return state.status === 'loaded' ? state.data : null;
  });

  readonly isLoading = computed(() => this.effectiveState().status === 'loading');

  readonly errorKey = computed(() => {
    const state = this.effectiveState();

    return state.status === 'error' ? state.errorKey : null;
  });

  // ==========================================
  // IDENTITÉ DU CLIENT
  // ==========================================

  readonly clientName = computed(() => {
    const client = this.client();

    return client ? fullPersonName(client.firstName, client.lastName) : '';
  });

  // ==========================================
  // DOSSIERS ACCESSIBLES
  // ==========================================

  readonly cases = computed(() => {
    const client = this.client();

    if (!client) {
      return [];
    }

    return client.cases.filter(
      (item) => item.associationStatus === 'accepted' && item.client.id === client.id,
    );
  });

  readonly currentCase = computed(() => {
    const id = this.client()?.currentCaseId;

    return this.cases().find((item) => item.id === id) ?? null;
  });

  // ==========================================
  // NAVIGATION VERS UN DOSSIER
  // ==========================================

  readonly caseNavigationAvailable = computed(() => !this.isPreview);

  openCase(caseId: string): void {
    if (!this.caseNavigationAvailable() || !this.cases().some((item) => item.id === caseId)) {
      return;
    }

    void this.router.navigate(['/notary/cases/detail'], {
      queryParams: {
        case: caseId,
      },
    });
  }

  openCurrentCase(): void {
    const item = this.currentCase();

    if (item) {
      this.openCase(item.id);
    }
  }

  // ==========================================
  // ICÔNES DES DOCUMENTS
  // ==========================================

  readonly documentIcons: Readonly<Record<NotaryClientDocumentCategory, string>> = {
    cadastral: 'cadastral.svg',

    energy: 'energy.svg',

    electricity: 'electricity.svg',

    agreement: 'agreement.svg',

    planning: 'planning.svg',

    other: 'documents.svg',
  };

  documentIcon(category: NotaryClientDocumentCategory): string {
    return `${this.icons}/${this.documentIcons[category] ?? 'documents.svg'}`;
  }

  // ==========================================
  // TÉLÉCHARGEMENT DES DOCUMENTS
  // ==========================================

  readonly downloadsAvailable = computed(() => !this.isPreview && !this.caseService.downloadPending());
  readonly downloadError = this.caseService.downloadError;


  downloadDocument(
    caseId: string,

    documentId: string,
  ): void {
    if (this.isPreview || !this.downloadsAvailable()) {
      return;
    }

    const item = this.cases().find((entry) => entry.id === caseId);

    if (!item?.documents?.some((document) => document.id === documentId)) {
      return;
    }

    this.caseService.download(caseId, [documentId]);
  }

  downloadArchive(caseId: string): void {
    if (this.isPreview || !this.downloadsAvailable()) {
      return;
    }

    const item = this.cases().find((entry) => entry.id === caseId);

    if (!item?.documents?.length) {
      return;
    }

    this.caseService.download(caseId, item.documents.map(document => document.id), true);
  }
}

import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';

import { toSignal } from '@angular/core/rxjs-interop';

import { TranslatePipe, TranslateService } from '@ngx-translate/core';

import { map } from 'rxjs';

import { DrawerComponent } from '../../../../shared/ui/drawer/drawer.component';

import { AvatarComponent } from '../../../../shared/ui/avatar/avatar.component';

import { StatusBadgeComponent } from '../../../../shared/ui/status-badge/status-badge.component';

import { AlertComponent } from '../../../../shared/ui/alert/alert.component';

import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';

import { PebBadgeComponent } from '../../../../shared/properties/components/peb-badge/peb-badge.component';

import type { NotaryRequestListItem } from '../../models/notary-requests.model';

import type { NotaryRequestDetailState } from '../../models/notary-request-detail.model';

import type { NotaryRequestDecisionAction } from '../../models/notary-request-decision.model';

import {
  NOTARY_DASHBOARD_KEYS,
  associationStatusTone,
  fullPersonName,
  formatPropertyLocation,
  formatNotaryPrice,
  formatNotaryRequestDate,
} from '../../pages/notary-dashboard/notary-dashboard-view';

import { canProcessNotaryRequest } from '../../pages/notary-requests/notary-requests-view';

@Component({
  selector: 'app-notary-request-drawer',

  standalone: true,

  imports: [
    TranslatePipe,
    DrawerComponent,
    AvatarComponent,
    StatusBadgeComponent,
    AlertComponent,
    LoadingStateComponent,
    PebBadgeComponent,
  ],

  templateUrl: './notary-request-drawer.component.html',

  styleUrl: './notary-request-drawer.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotaryRequestDrawerComponent {
  private readonly translate = inject(TranslateService);

  readonly keys = 'notaryManagement.requests.drawer';

  readonly sharedKeys = NOTARY_DASHBOARD_KEYS;

  // ==========================================
  // CONFIGURATION
  // ==========================================

  readonly open = input(false);

  readonly preview = input(false);

  readonly summary = input<NotaryRequestListItem | null>(null);

  readonly detailState = input<NotaryRequestDetailState>({
    status: 'unavailable',
  });

  // ==========================================
  // ÉVÉNEMENTS
  // ==========================================

  readonly closed = output<void>();

  readonly decisionRequested = output<NotaryRequestDecisionAction>();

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

  readonly statusTone = associationStatusTone;

  readonly formatDate = (value: string): string => formatNotaryRequestDate(value, this.locale());

  readonly formatNumber = (value: number): string =>
    new Intl.NumberFormat(this.locale(), {
      maximumFractionDigits: 2,
    }).format(value);

  // ==========================================
  // DONNÉES DE LA DEMANDE
  // ==========================================

  readonly detail = computed(() => {
    if (this.preview()) {
      return null;
    }

    const state = this.detailState();

    return state.status === 'loaded' ? state.detail : null;
  });

  readonly request = computed(() => {
    if (this.preview()) {
      return null;
    }

    return this.detail() ?? this.summary();
  });

  readonly loading = computed(() => !this.preview() && this.detailState().status === 'loading');

  readonly errorKey = computed(() => {
    if (this.preview()) {
      return null;
    }

    const state = this.detailState();

    return state.status === 'error' ? state.errorKey : null;
  });

  // ==========================================
  // IDENTITÉ DU DEMANDEUR
  // ==========================================

  readonly clientName = computed(() => {
    const client = this.request()?.client;

    return client ? fullPersonName(client.firstName, client.lastName) : '';
  });

  // ==========================================
  // INFORMATIONS DU BIEN
  // ==========================================

  readonly property = computed(() => this.request()?.property ?? null);

  readonly propertyDetail = computed(() => this.detail()?.property ?? null);

  readonly agency = computed(() => this.propertyDetail()?.agency ?? null);

  readonly propertyLocation = computed(() => {
    const property = this.property();

    return property ? formatPropertyLocation(property) : '—';
  });

  readonly price = computed(() => formatNotaryPrice(this.property()?.price ?? null, this.locale()));

  // ==========================================
  // EN-TÊTE DU DRAWER
  // ==========================================

  readonly descriptionParams = computed(() => {
    const request = this.request();

    return {
      reference: request?.reference ?? '—',

      date: request ? this.formatDate(request.receivedAt) : '—',
    };
  });

  readonly pending = computed(() => this.request()?.status === 'pending');

  readonly showDecisionActions = computed(() => {
    const request = this.request();

    return this.preview() || (request !== null && canProcessNotaryRequest(request.status));
  });

  // ==========================================
  // FERMETURE
  // ==========================================

  onClose(): void {
    this.closed.emit();
  }

  // ==========================================
  // TRAITEMENT DE LA DEMANDE
  // ==========================================

  readonly decisionDisabled = computed(() => {
    if (this.preview()) {
      return false;
    }

    return !this.pending() || !this.detail() || this.loading() || this.errorKey() !== null;
  });

  onDecision(action: NotaryRequestDecisionAction): void {
    if (!this.showDecisionActions() || this.decisionDisabled()) {
      return;
    }

    this.decisionRequested.emit(action);
  }
}

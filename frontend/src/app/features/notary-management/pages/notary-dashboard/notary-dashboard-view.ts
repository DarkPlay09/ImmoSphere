import type { NotaryDashboardCounts } from '../../models/notary-dashboard.model';

import type { NotaryAssociationStatus } from '../../models/notary-request.model';

import type { UiTone } from '../../../../shared/ui/ui-tone.model';

// ==========================================
// CONFIGURATION
// ==========================================

export const NOTARY_DASHBOARD_KEYS = 'notaryManagement.dashboard';

// ==========================================
// MODÈLE DE PRÉSENTATION DES STATISTIQUES
// ==========================================

export interface NotaryDashboardStatCard {
  id: keyof NotaryDashboardCounts;

  labelKey: string;

  actionLabelKey: string;

  value: number | null;

  tone: UiTone;
}

type StatCardDefinition = Omit<NotaryDashboardStatCard, 'value'>;

// ==========================================
// CONFIGURATION DES CARTES
// ==========================================

const STAT_CARDS: readonly StatCardDefinition[] = [
  {
    id: 'pendingRequests',

    labelKey: `${NOTARY_DASHBOARD_KEYS}.stats.pendingRequests`,

    actionLabelKey: `${NOTARY_DASHBOARD_KEYS}.stats.pendingRequestsLink`,

    tone: 'primary',
  },
  {
    id: 'clients',

    labelKey: `${NOTARY_DASHBOARD_KEYS}.stats.clients`,

    actionLabelKey: `${NOTARY_DASHBOARD_KEYS}.stats.clientsLink`,

    tone: 'neutral',
  },
  {
    id: 'availableDocuments',

    labelKey: `${NOTARY_DASHBOARD_KEYS}.stats.availableDocuments`,

    actionLabelKey: `${NOTARY_DASHBOARD_KEYS}.stats.availableDocumentsLink`,

    tone: 'warning',
  },
];

// ==========================================
// CONSTRUCTION DES CARTES STATISTIQUES
// ==========================================

export function notaryDashboardStatCards(
  counts: NotaryDashboardCounts | null,
): NotaryDashboardStatCard[] {
  return STAT_CARDS.map((card) => ({
    ...card,

    value: counts?.[card.id] ?? null,
  }));
}

// ==========================================
// STATUT DES ASSOCIATIONS
// ==========================================

const ASSOCIATION_STATUS_TONES: Record<NotaryAssociationStatus, UiTone> = {
  pending: 'warning',
  accepted: 'success',
  refused: 'danger',
  expired: 'neutral',
  replaced: 'neutral',
};

export function associationStatusTone(status: NotaryAssociationStatus): UiTone {
  return ASSOCIATION_STATUS_TONES[status];
}

// ==========================================
// FORMATAGE DU NOM
// ==========================================

export function fullPersonName(firstName: string, lastName: string): string {
  return [firstName.trim(), lastName.trim()].filter(Boolean).join(' ');
}

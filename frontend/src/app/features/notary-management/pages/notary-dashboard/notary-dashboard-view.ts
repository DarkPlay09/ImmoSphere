import type { NotaryDashboardCounts } from '../../models/notary-dashboard.model';

import type { NotaryAssociationStatus } from '../../models/notary-request.model';

import type { NotaryPropertySummary } from '../../models/notary-property.model';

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

  iconSrc: string;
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

    iconSrc: 'icons/notary-dashboard/stat-requests.svg',
  },
  {
    id: 'clients',

    labelKey: `${NOTARY_DASHBOARD_KEYS}.stats.clients`,

    actionLabelKey: `${NOTARY_DASHBOARD_KEYS}.stats.clientsLink`,

    tone: 'neutral',

    iconSrc: 'icons/notary-dashboard/stat-clients.svg',
  },
  {
    id: 'availableDocuments',

    labelKey: `${NOTARY_DASHBOARD_KEYS}.stats.availableDocuments`,

    actionLabelKey: `${NOTARY_DASHBOARD_KEYS}.stats.availableDocumentsLink`,

    tone: 'warning',

    iconSrc: 'icons/notary-dashboard/stat-documents.svg',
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

// ==========================================
// FORMATAGE DE LA LOCALISATION
// ==========================================

export function formatPropertyLocation(
  property: NotaryPropertySummary,
): string {
  const city = [
    property.city,
    property.postalCode,
  ]
    .filter(Boolean)
    .join(' ');

  return [
    city,
    property.locationLabel,
  ]
    .filter(Boolean)
    .join(' · ');
}

// ==========================================
// FORMATAGE DES PRIX
// ==========================================

export function formatNotaryPrice(
  price: number | null,
  locale: string,
): string {
  if (price === null) {
    return '—';
  }

  return new Intl.NumberFormat(locale, {
    style: 'currency',
    currency: 'EUR',
    maximumFractionDigits: 2,
    minimumFractionDigits: 0,
  }).format(price);
}

// ==========================================
// FORMATAGE DES DATES
// ==========================================

export function formatNotaryRequestDate(
  value: string,
  locale: string,
): string {
  const date = new Date(value);

  if (Number.isNaN(date.getTime())) {
    return '—';
  }

  return new Intl.DateTimeFormat(locale, {
    dateStyle: 'medium',
    timeStyle: 'short',
    timeZone: 'Europe/Brussels',
  }).format(date);
}

// ==========================================
// FORMATAGE DES DOCUMENTS
// ==========================================

export function formatDocumentSize(
  sizeInBytes: number | null,
  locale: string,
): string {
  if (sizeInBytes === null || sizeInBytes < 0) {
    return '—';
  }

  const formatter = new Intl.NumberFormat(locale, {
    maximumFractionDigits: 1,
  });

  if (sizeInBytes < 1024) {
    return `${formatter.format(sizeInBytes)} B`;
  }

  if (sizeInBytes < 1024 * 1024) {
    return `${formatter.format(sizeInBytes / 1024)} KB`;
  }

  return `${formatter.format(sizeInBytes / (1024 * 1024))} MB`;
}

export function formatDocumentType(
  mimeType: string | null,
): string {
  if (!mimeType) {
    return '—';
  }

  if (mimeType === 'application/pdf') {
    return 'PDF';
  }

  return mimeType;
}

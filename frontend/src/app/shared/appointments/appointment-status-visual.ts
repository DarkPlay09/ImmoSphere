/** Statuts visuels unifiés des rendez-vous (calendrier, liste et légende, KAN-441). */
export type AppointmentVisualStatus = 'pending' | 'confirmed' | 'modified' | 'cancelled' | 'refused' | 'past';

/**
 * Définition visuelle unique d'un statut : couleurs contrastées (WCAG AA >= 6.5:1),
 * symbole distinct (jamais la couleur seule) et clé de traduction.
 */
export interface AppointmentStatusVisual {
  readonly status: AppointmentVisualStatus;
  readonly labelKey: string;
  readonly background: string;
  readonly text: string;
  readonly border: string;
  readonly dot: string;
  readonly symbol: string;
}

/** Source unique de vérité statut -> couleur -> symbole -> clé de traduction. */
export const APPOINTMENT_STATUS_VISUALS: Readonly<Record<AppointmentVisualStatus, AppointmentStatusVisual>> = {
  pending: {
    status: 'pending',
    labelKey: 'appointments.calendar.legend.pending',
    background: '#fef3c7',
    text: '#7c4a03',
    border: '#d97706',
    dot: '#b45309',
    symbol: '◷',
  },
  confirmed: {
    status: 'confirmed',
    labelKey: 'appointments.calendar.legend.confirmed',
    background: '#e5f5eb',
    text: '#1c5737',
    border: '#21633f',
    dot: '#21633f',
    symbol: '✓',
  },
  modified: {
    status: 'modified',
    labelKey: 'appointments.calendar.legend.modified',
    background: '#f1e2f4',
    text: '#521453',
    border: '#6c2d6b',
    dot: '#6c2d6b',
    symbol: '⇄',
  },
  cancelled: {
    status: 'cancelled',
    labelKey: 'appointments.calendar.legend.cancelled',
    background: '#eae7ee',
    text: '#4a4450',
    border: '#81737d',
    dot: '#6e6675',
    symbol: '⊘',
  },
  refused: {
    status: 'refused',
    labelKey: 'appointments.calendar.legend.refused',
    background: '#fbd9d7',
    text: '#93000a',
    border: '#b42318',
    dot: '#b42318',
    symbol: '✕',
  },
  past: {
    status: 'past',
    labelKey: 'appointments.calendar.legend.past',
    background: '#f0edf4',
    text: '#4f434c',
    border: '#b7aeb8',
    dot: '#81737d',
    symbol: '•',
  },
};

/** Statuts minimaux affichés dans la légende du calendrier particulier. */
export const DEFAULT_CALENDAR_LEGEND_STATUSES: readonly AppointmentVisualStatus[] = [
  'pending',
  'confirmed',
  'modified',
  'cancelled',
];

/** Statuts présents dans le calendrier de l'espace agence (inclut refusé et terminé/passé). */
export const AGENCY_CALENDAR_LEGEND_STATUSES: readonly AppointmentVisualStatus[] = [
  'pending',
  'confirmed',
  'modified',
  'cancelled',
  'refused',
  'past',
];

export function getAppointmentStatusVisual(status: AppointmentVisualStatus): AppointmentStatusVisual {
  return APPOINTMENT_STATUS_VISUALS[status];
}

/**
 * Résout le statut visuel d'un rendez-vous à partir de son libellé backend ou frontend,
 * de l'existence d'une modification en attente et de son caractère passé/expiré.
 */
export function resolveAppointmentVisualStatus(
  rawStatus: string | null | undefined,
  hasPendingModification = false,
  isExpiredOrPast = false,
): AppointmentVisualStatus {
  const normalized = (rawStatus ?? '')
    .trim()
    .toLowerCase()
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '');

  if (normalized === 'accepte' || normalized === 'confirme' || normalized === 'confirmed') {
    return hasPendingModification ? 'modified' : 'confirmed';
  }

  if (normalized === 'propose' || normalized === 'en attente' || normalized === 'pending') {
    if (hasPendingModification) {
      return 'modified';
    }
    return isExpiredOrPast ? 'past' : 'pending';
  }

  if (normalized === 'modifie' || normalized === 'modified') {
    return 'modified';
  }

  if (normalized === 'annule' || normalized === 'cancelled' || normalized === 'canceled') {
    return 'cancelled';
  }

  if (normalized === 'refuse' || normalized === 'refused') {
    return 'refused';
  }

  return 'past';
}

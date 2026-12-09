// ==========================================
// CONFIGURATION
// ==========================================

export const NOTARY_CASE_INFORMATION_KEYS = 'notaryManagement.cases.detail.information';

export const NOTARY_CASE_INFORMATION_ICONS = 'icons/notary-case-information';

// ==========================================
// FORMATAGE DES NOMBRES
// ==========================================

export function formatCaseInformationNumber(
  value: number | null | undefined,

  locale: string,
): string {
  if (typeof value !== 'number' || !Number.isFinite(value)) {
    return '—';
  }

  return new Intl.NumberFormat(locale, {
    maximumFractionDigits: 2,
  }).format(value);
}

// ==========================================
// FORMATAGE DU PRIX CONVENU
// ==========================================

export function formatCaseAgreedPrice(
  value: number | null | undefined,

  locale: string,
): string {
  if (typeof value !== 'number' || !Number.isFinite(value) || value < 0) {
    return '—';
  }

  return new Intl.NumberFormat(locale, {
    style: 'currency',

    currency: 'EUR',

    maximumFractionDigits: 2,

    minimumFractionDigits: 0,
  }).format(value);
}

// ==========================================
// VALIDATION DE LA PROGRESSION
// ==========================================

export function resolveCaseProgress(value: number | null | undefined): number | null {
  if (typeof value !== 'number' || !Number.isFinite(value) || value < 0 || value > 100) {
    return null;
  }

  return value;
}

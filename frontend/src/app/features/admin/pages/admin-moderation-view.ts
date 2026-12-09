import { HttpErrorResponse } from '@angular/common/http';

import { apiErrorCode } from './admin-administrators/admin-administrators-view';
import type { ModerationDecision } from '../models/admin-moderation.model';

const LOCALES: Record<string, string> = {
  fr: 'fr-BE',
  nl: 'nl-BE',
  de: 'de-BE',
  en: 'en-GB',
};

const KNOWN_REASON_CODES = new Set([
  'INAPPROPRIATE_BEHAVIOR',
  'SPAM',
  'MISLEADING_INFORMATION',
  'MISLEADING_CONTENT',
  'SUSPICIOUS_INFORMATION',
  'INAPPROPRIATE_PHOTOS',
  'INAPPROPRIATE_LANGUAGE',
  'FALSE_INFORMATION',
  'OFF_TOPIC',
  'OTHER',
]);

export function formatShortDate(isoDate: string | null, language: string): string | null {
  if (!isoDate) {
    return null;
  }

  const parsed = new Date(isoDate);
  if (Number.isNaN(parsed.getTime())) {
    return null;
  }

  const locale = LOCALES[language] ?? 'fr-BE';
  return new Intl.DateTimeFormat(locale, {
    day: '2-digit',
    month: 'short',
    year: 'numeric',
  }).format(parsed);
}

export function formatDateTime(isoDate: string | null, language: string): string | null {
  if (!isoDate) {
    return null;
  }

  const parsed = new Date(isoDate);
  if (Number.isNaN(parsed.getTime())) {
    return null;
  }

  const locale = LOCALES[language] ?? 'fr-BE';
  const datePart = new Intl.DateTimeFormat(locale, {
    day: '2-digit',
    month: 'short',
    year: 'numeric',
  }).format(parsed);
  const timePart = new Intl.DateTimeFormat(locale, {
    hour: '2-digit',
    minute: '2-digit',
  }).format(parsed);
  return `${datePart} · ${timePart}`;
}

export function formatCurrency(price: number | null, language: string): string | null {
  if (price === null || !Number.isFinite(price)) {
    return null;
  }

  const locale = LOCALES[language] ?? 'fr-BE';
  return new Intl.NumberFormat(locale, {
    style: 'currency',
    currency: 'EUR',
    maximumFractionDigits: 0,
  }).format(price);
}

export function reasonLabelKey(code: string | null | undefined): string {
  const normalized = (code ?? '').trim().toUpperCase();
  if (KNOWN_REASON_CODES.has(normalized)) {
    return `admin.moderation.reasons.${normalized}`;
  }
  return 'admin.moderation.reasons.OTHER';
}

export function extractConflictDecision(error: unknown): ModerationDecision | null {
  if (error instanceof HttpErrorResponse && error.error && typeof error.error === 'object') {
    const decision = (error.error as { decision?: unknown }).decision;
    if (
      decision &&
      typeof decision === 'object' &&
      typeof (decision as { motif?: unknown }).motif === 'string' &&
      typeof (decision as { dateTraitementUtc?: unknown }).dateTraitementUtc === 'string'
    ) {
      return decision as ModerationDecision;
    }
  }
  return null;
}

export function moderationErrorKey(error: unknown): string {
  const code = apiErrorCode(error);
  switch (code) {
    case 'ADMIN_REQUIRED':
      return 'admin.errors.forbidden';
    case 'SEARCH_TOO_LONG':
      return 'admin.errors.searchTooLong';
    case 'MODERATION_REASON_REQUIRED':
      return 'admin.moderation.errors.reasonRequired';
    case 'WARNING_MESSAGE_REQUIRED':
      return 'admin.moderation.errors.warningRequired';
    case 'MODERATION_TEXT_TOO_LONG':
      return 'admin.moderation.errors.textTooLong';
    case 'INVALID_SUSPENSION_TYPE':
      return 'admin.moderation.errors.invalidSuspensionType';
    case 'INVALID_SUSPENSION_DURATION':
      return 'admin.moderation.errors.invalidSuspensionDuration';
    case 'CANNOT_MODERATE_ADMIN':
      return 'admin.moderation.errors.cannotModerateAdmin';
    case 'USER_ALREADY_SUSPENDED':
      return 'admin.moderation.errors.userAlreadySuspended';
    case 'USER_NOT_SUSPENDED':
      return 'admin.moderation.errors.userNotSuspended';
    case 'LISTING_NOT_FOUND':
      return 'admin.moderation.errors.listingNotFound';
    case 'LISTING_ALREADY_REMOVED':
      return 'admin.moderation.errors.listingAlreadyRemoved';
    case 'REVIEW_NOT_FOUND':
      return 'admin.moderation.errors.reviewNotFound';
    case 'REVIEW_ALREADY_DELETED':
      return 'admin.moderation.errors.reviewAlreadyDeleted';
    case 'ADMIN_USER_NOT_FOUND':
      return 'admin.moderation.errors.userNotFound';
    default:
      if (error instanceof HttpErrorResponse && error.status === 403) {
        return 'admin.errors.forbidden';
      }
      return 'admin.errors.actionFailed';
  }
}

export function isAlreadyProcessedConflict(error: unknown): boolean {
  const code = apiErrorCode(error);
  return (
    code === 'LISTING_ALREADY_REMOVED' ||
    code === 'REVIEW_ALREADY_DELETED' ||
    code === 'USER_ALREADY_SUSPENDED' ||
    code === 'USER_NOT_SUSPENDED'
  );
}

export function starSlots(note: number): readonly boolean[] {
  const clamped = Math.max(0, Math.min(5, Math.round(note)));
  return [1, 2, 3, 4, 5].map((index) => index <= clamped);
}

export function formatLocation(localite: string | null, codePostal: string | null): string {
  return [localite, codePostal].filter((part) => Boolean(part && part.trim())).join(' ');
}

import { HttpErrorResponse } from '@angular/common/http';

import type { AdminAccount, AdminCandidate, AdminIneligibilityReason } from '../../models/admin.model';

const LOCALES: Record<string, string> = {
  fr: 'fr-BE',
  nl: 'nl-BE',
  de: 'de-BE',
  en: 'en-GB',
};

export function adminFullName(person: { readonly prenom: string; readonly nom: string }): string {
  return `${person.prenom} ${person.nom}`.trim();
}

export function adminInitials(person: { readonly prenom: string; readonly nom: string }): string {
  const first = person.prenom.trim().charAt(0);
  const last = person.nom.trim().charAt(0);
  return `${first}${last}`.toUpperCase() || '?';
}

export function formatAttributionDate(isoDate: string | null, language: string): string | null {
  if (!isoDate) {
    return null;
  }

  const parsed = new Date(isoDate);
  if (Number.isNaN(parsed.getTime())) {
    return null;
  }

  const locale = LOCALES[language] ?? 'fr-BE';
  return new Intl.DateTimeFormat(locale, {
    day: 'numeric',
    month: 'long',
    year: 'numeric',
  }).format(parsed);
}

export function apiErrorCode(error: unknown): string | null {
  if (error instanceof HttpErrorResponse && error.error && typeof error.error === 'object') {
    const code = (error.error as { code?: unknown }).code;
    return typeof code === 'string' ? code : null;
  }
  return null;
}

export function loadAdministratorsErrorKey(error: unknown): string {
  const status = error instanceof HttpErrorResponse ? error.status : 0;
  if (status === 403) {
    return 'admin.errors.forbidden';
  }
  if (status === 400 && apiErrorCode(error) === 'SEARCH_TOO_LONG') {
    return 'admin.errors.searchTooLong';
  }
  return 'admin.errors.loadFailed';
}

export function grantAdminErrorKey(error: unknown): string {
  switch (apiErrorCode(error)) {
    case 'ACCOUNT_ALREADY_HAS_ROLE':
      return 'admin.administrators.addDialog.errors.accountAlreadyHasRole';
    case 'ADMIN_ALREADY_EXISTS':
      return 'admin.administrators.addDialog.errors.alreadyAdmin';
    case 'ADMIN_USER_NOT_FOUND':
      return 'admin.administrators.addDialog.errors.userNotFound';
    default:
      return 'admin.errors.actionFailed';
  }
}

export function revokeAdminErrorKey(error: unknown): string {
  switch (apiErrorCode(error)) {
    case 'LAST_ADMIN_CANNOT_BE_REMOVED':
      return 'admin.administrators.revokeDialog.errors.lastAdmin';
    case 'ADMIN_ALREADY_REVOKED':
      return 'admin.administrators.revokeDialog.errors.alreadyRevoked';
    case 'ADMIN_USER_NOT_FOUND':
      return 'admin.administrators.revokeDialog.errors.userNotFound';
    default:
      return 'admin.errors.actionFailed';
  }
}

export function ineligibilityLabelKey(reason: AdminIneligibilityReason | null): string | null {
  if (reason === 'ADMIN_ALREADY_EXISTS') {
    return 'admin.administrators.addDialog.ineligible.alreadyAdmin';
  }
  if (reason === 'ACCOUNT_ALREADY_HAS_ROLE') {
    return 'admin.administrators.addDialog.ineligible.professionalRole';
  }
  return null;
}

export function emptyAdministratorsKeys(hasSearch: boolean): { title: string; description: string } {
  return hasSearch
    ? {
        title: 'admin.administrators.empty.searchTitle',
        description: 'admin.administrators.empty.searchDescription',
      }
    : {
        title: 'admin.administrators.empty.title',
        description: 'admin.administrators.empty.description',
      };
}

export function candidateRoleKey(candidate: AdminCandidate): string {
  switch (candidate.rolePrincipal) {
    case 'Administrateur':
      return 'management.roles.admin';
    case 'Notaire':
      return 'management.roles.notary';
    case 'Agent gestionnaire':
      return 'management.roles.agencyManager';
    case 'Agent immobilier':
      return 'management.roles.realEstateAgent';
    default:
      return 'management.roles.client';
  }
}

export function isRevokedConflict(error: unknown): boolean {
  return apiErrorCode(error) === 'ADMIN_ALREADY_REVOKED';
}

export function isAdminActive(account: AdminAccount): boolean {
  return account.statut === 'active';
}

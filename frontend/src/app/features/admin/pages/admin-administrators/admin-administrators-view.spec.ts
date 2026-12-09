import { HttpErrorResponse } from '@angular/common/http';

import {
  adminFullName,
  adminInitials,
  emptyAdministratorsKeys,
  formatAttributionDate,
  grantAdminErrorKey,
  ineligibilityLabelKey,
  loadAdministratorsErrorKey,
  revokeAdminErrorKey,
} from './admin-administrators-view';

const httpError = (status: number, code?: string): HttpErrorResponse =>
  new HttpErrorResponse({ status, error: code ? { code, message: '' } : null });

describe('admin-administrators-view', () => {
  it('construit le nom complet et les initiales', () => {
    expect(adminFullName({ prenom: 'Camille', nom: 'Moreau' })).toBe('Camille Moreau');
    expect(adminInitials({ prenom: 'Camille', nom: 'Moreau' })).toBe('CM');
    expect(adminInitials({ prenom: '', nom: '' })).toBe('?');
  });

  it('formate une date ISO et renvoie null pour une date absente ou invalide', () => {
    expect(formatAttributionDate(null, 'fr')).toBeNull();
    expect(formatAttributionDate('invalide', 'fr')).toBeNull();
    expect(formatAttributionDate('2026-09-10T08:00:00Z', 'fr')).toContain('2026');
  });

  it('associe les codes API stables aux clés de traduction', () => {
    expect(loadAdministratorsErrorKey(httpError(403, 'ADMIN_REQUIRED'))).toBe('admin.errors.forbidden');
    expect(loadAdministratorsErrorKey(httpError(400, 'SEARCH_TOO_LONG'))).toBe('admin.errors.searchTooLong');
    expect(loadAdministratorsErrorKey(httpError(500))).toBe('admin.errors.loadFailed');

    expect(grantAdminErrorKey(httpError(409, 'ACCOUNT_ALREADY_HAS_ROLE'))).toBe(
      'admin.administrators.addDialog.errors.accountAlreadyHasRole',
    );
    expect(grantAdminErrorKey(httpError(409, 'ADMIN_ALREADY_EXISTS'))).toBe(
      'admin.administrators.addDialog.errors.alreadyAdmin',
    );

    expect(revokeAdminErrorKey(httpError(409, 'LAST_ADMIN_CANNOT_BE_REMOVED'))).toBe(
      'admin.administrators.revokeDialog.errors.lastAdmin',
    );
    expect(revokeAdminErrorKey(httpError(409, 'ADMIN_ALREADY_REVOKED'))).toBe(
      'admin.administrators.revokeDialog.errors.alreadyRevoked',
    );
  });

  it('distingue les libellés d’inéligibilité et les états vides', () => {
    expect(ineligibilityLabelKey('ACCOUNT_ALREADY_HAS_ROLE')).toBe(
      'admin.administrators.addDialog.ineligible.professionalRole',
    );
    expect(ineligibilityLabelKey('ADMIN_ALREADY_EXISTS')).toBe(
      'admin.administrators.addDialog.ineligible.alreadyAdmin',
    );
    expect(ineligibilityLabelKey(null)).toBeNull();

    expect(emptyAdministratorsKeys(true).title).toBe('admin.administrators.empty.searchTitle');
    expect(emptyAdministratorsKeys(false).title).toBe('admin.administrators.empty.title');
  });
});

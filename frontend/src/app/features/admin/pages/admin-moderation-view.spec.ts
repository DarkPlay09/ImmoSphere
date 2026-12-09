import { HttpErrorResponse } from '@angular/common/http';

import {
  extractConflictDecision,
  formatLocation,
  isAlreadyProcessedConflict,
  moderationErrorKey,
  reasonLabelKey,
  starSlots,
} from './admin-moderation-view';

describe('admin-moderation-view helpers', () => {
  it('mappe les codes d’erreur stables de modération vers des clés de traduction', () => {
    const err = (code: string, status = 409) =>
      new HttpErrorResponse({ status, error: { code, message: 'err' } });

    expect(moderationErrorKey(err('MODERATION_REASON_REQUIRED', 400))).toBe(
      'admin.moderation.errors.reasonRequired',
    );
    expect(moderationErrorKey(err('CANNOT_MODERATE_ADMIN'))).toBe(
      'admin.moderation.errors.cannotModerateAdmin',
    );
    expect(moderationErrorKey(err('LISTING_ALREADY_REMOVED'))).toBe(
      'admin.moderation.errors.listingAlreadyRemoved',
    );
    expect(moderationErrorKey(err('REVIEW_ALREADY_DELETED'))).toBe(
      'admin.moderation.errors.reviewAlreadyDeleted',
    );
    expect(isAlreadyProcessedConflict(err('LISTING_ALREADY_REMOVED'))).toBe(true);
    expect(isAlreadyProcessedConflict(err('CANNOT_MODERATE_ADMIN'))).toBe(false);
  });

  it('extrait la décision enregistrée depuis une erreur 409 de concurrence', () => {
    const error = new HttpErrorResponse({
      status: 409,
      error: {
        code: 'LISTING_ALREADY_REMOVED',
        decision: { motif: 'Annonce frauduleuse', dateTraitementUtc: '2026-12-09T10:00:00Z' },
      },
    });

    expect(extractConflictDecision(error)).toEqual({
      motif: 'Annonce frauduleuse',
      dateTraitementUtc: '2026-12-09T10:00:00Z',
    });
  });

  it('calcule les étoiles, les motifs connus et la localisation', () => {
    expect(starSlots(2)).toEqual([true, true, false, false, false]);
    expect(reasonLabelKey('MISLEADING_CONTENT')).toBe('admin.moderation.reasons.MISLEADING_CONTENT');
    expect(reasonLabelKey('UNKNOWN_CODE')).toBe('admin.moderation.reasons.OTHER');
    expect(formatLocation('Liège', '4000')).toBe('Liège 4000');
  });
});

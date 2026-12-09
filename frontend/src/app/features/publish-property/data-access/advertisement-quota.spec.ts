import { HttpErrorResponse } from '@angular/common/http';

import {
  advertisementQuotaInfo,
  advertisementQuotaLimit,
  aiLockGuidanceForRole,
  isPremiumRequiredError,
  quotaFeedbackForRole,
} from './advertisement-quota';

const error = (status: number, body: unknown): HttpErrorResponse =>
  new HttpErrorResponse({ status, error: body });

describe('advertisement-quota', () => {
  it('lit la limite et le nombre actuel d’une réponse 409 « advertisement_quota_reached »', () => {
    expect(advertisementQuotaInfo(error(409, { code: 'advertisement_quota_reached', limite: 2, actuel: 2 }))).toEqual({
      limit: 2,
      current: 2,
    });
    expect(advertisementQuotaLimit(error(409, { code: 'advertisement_quota_reached', limite: 2 }))).toBe(2);
  });

  it('ignore les autres réponses et erreurs', () => {
    expect(advertisementQuotaLimit(error(409, { code: 'incomplete_advertisement' }))).toBeNull();
    expect(advertisementQuotaLimit(error(409, { code: 'advertisement_quota_reached' }))).toBeNull();
    expect(advertisementQuotaLimit(error(400, { code: 'advertisement_quota_reached', limite: 2 }))).toBeNull();
    expect(advertisementQuotaLimit(error(409, null))).toBeNull();
    expect(advertisementQuotaLimit(new Error('réseau'))).toBeNull();
  });

  it('adapte le message de quota et la redirection au rôle (gestionnaire, agent simple, particulier)', () => {
    expect(quotaFeedbackForRole('Agent gestionnaire')).toEqual({
      messageKey: 'publishProperty.publicationStep.states.quotaReachedManager',
      actionRoute: '/agency/subscription',
      actionLabelKey: 'publishProperty.publicationStep.actions.manageSubscription',
    });
    expect(quotaFeedbackForRole('Agent immobilier')).toEqual({
      messageKey: 'publishProperty.publicationStep.states.quotaReachedAgent',
      actionRoute: null,
      actionLabelKey: null,
    });
    expect(quotaFeedbackForRole('Client')).toEqual({
      messageKey: 'publishProperty.publicationStep.states.quotaReachedOwner',
      actionRoute: '/account/subscription',
      actionLabelKey: 'publishProperty.publicationStep.actions.upgradePremium',
    });
  });

  it('détecte 403 PREMIUM_REQUIRED et oriente le message IA verrouillée selon le rôle', () => {
    expect(isPremiumRequiredError(error(403, { code: 'PREMIUM_REQUIRED' }))).toBe(true);
    expect(isPremiumRequiredError(error(403, { code: 'OTHER' }))).toBe(false);
    expect(isPremiumRequiredError(error(401, { code: 'PREMIUM_REQUIRED' }))).toBe(false);

    expect(aiLockGuidanceForRole('Agent gestionnaire').actionRoute).toBe('/agency/subscription');
    expect(aiLockGuidanceForRole('Agent immobilier').actionRoute).toBeNull();
    expect(aiLockGuidanceForRole('Client').actionRoute).toBe('/account/subscription');
  });
});

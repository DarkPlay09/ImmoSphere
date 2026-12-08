import { HttpErrorResponse } from '@angular/common/http';

import { advertisementQuotaLimit } from './advertisement-quota';

describe('advertisementQuotaLimit', () => {
  const error = (status: number, body: unknown) => new HttpErrorResponse({ status, error: body });

  it('lit la limite d’une réponse 409 « advertisement_quota_reached »', () => {
    expect(advertisementQuotaLimit(error(409, { code: 'advertisement_quota_reached', limite: 5 }))).toBe(5);
  });

  it('ignore les autres conflits, statuts, corps et erreurs', () => {
    expect(advertisementQuotaLimit(error(409, { code: 'incomplete_advertisement' }))).toBeNull();
    expect(advertisementQuotaLimit(error(409, { code: 'advertisement_quota_reached' }))).toBeNull();
    expect(advertisementQuotaLimit(error(400, { code: 'advertisement_quota_reached', limite: 5 }))).toBeNull();
    expect(advertisementQuotaLimit(error(409, null))).toBeNull();
    expect(advertisementQuotaLimit(new Error('réseau'))).toBeNull();
  });
});

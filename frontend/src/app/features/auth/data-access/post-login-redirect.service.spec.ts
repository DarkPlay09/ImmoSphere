import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom, of, throwError } from 'rxjs';

import { AgencyManagementService } from '../../agency-management/data-access/agency-management.service';
import { PostLoginRedirectService, safeReturnUrl } from './post-login-redirect.service';

describe('PostLoginRedirectService', () => {
  let agencyApi: { getProfile: ReturnType<typeof vi.fn> };
  let service: PostLoginRedirectService;

  beforeEach(() => {
    agencyApi = { getProfile: vi.fn(() => of({ name: 'Immo Meuse (démo)' })) };
    TestBed.configureTestingModule({
      providers: [{ provide: AgencyManagementService, useValue: agencyApi }],
    });
    service = TestBed.inject(PostLoginRedirectService);
  });

  it('envoie l’agent gestionnaire sur son tableau de bord', async () => {
    expect(await firstValueFrom(service.resolve(null))).toBe('/agency');
  });

  it('garde l’accueil pour les autres rôles (403) et un agent sans agence (404)', async () => {
    agencyApi.getProfile.mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 403 })));
    expect(await firstValueFrom(service.resolve(null))).toBe('/');

    agencyApi.getProfile.mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 404 })));
    expect(await firstValueFrom(service.resolve(null))).toBe('/');
  });

  it('donne la priorité à un returnUrl explicite sans interroger l’API', async () => {
    expect(await firstValueFrom(service.resolve('/account/profile'))).toBe('/account/profile');
    expect(agencyApi.getProfile).not.toHaveBeenCalled();
  });

  it('refuse une adresse de retour qui sortirait du site', () => {
    expect(safeReturnUrl('//evil.example')).toBeNull();
    expect(safeReturnUrl('/\\evil.example')).toBeNull();
    expect(safeReturnUrl('https://evil.example')).toBeNull();
    expect(safeReturnUrl('')).toBeNull();
    expect(safeReturnUrl('/agency/team')).toBe('/agency/team');
  });
});

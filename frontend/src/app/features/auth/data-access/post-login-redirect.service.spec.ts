import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom, of, throwError } from 'rxjs';

import { AdminApiService } from '../../admin/data-access/admin-api.service';
import { AgencyMemberService } from '../../agency-management/data-access/agency-member.service';
import { PostLoginRedirectService, safeReturnUrl } from './post-login-redirect.service';

describe('PostLoginRedirectService', () => {
  let adminApi: { getAccess: ReturnType<typeof vi.fn> };
  let agencyMemberApi: { getProfile: ReturnType<typeof vi.fn> };
  let service: PostLoginRedirectService;

  beforeEach(() => {
    adminApi = { getAccess: vi.fn(() => throwError(() => new HttpErrorResponse({ status: 403 }))) };
    agencyMemberApi = { getProfile: vi.fn(() => of({ isManager: true, agency: { id: 1, name: 'Immo Meuse (démo)' } })) };
    TestBed.configureTestingModule({
      providers: [
        { provide: AdminApiService, useValue: adminApi },
        { provide: AgencyMemberService, useValue: agencyMemberApi },
      ],
    });
    service = TestBed.inject(PostLoginRedirectService);
  });

  it('envoie l’administrateur sur le tableau de bord admin après connexion', async () => {
    adminApi.getAccess.mockReturnValueOnce(
      of({ id: 1, prenom: 'Alex', nom: 'Admin', email: 'admin@example.test' }),
    );
    expect(await firstValueFrom(service.resolve(null))).toBe('/admin');
    expect(agencyMemberApi.getProfile).not.toHaveBeenCalled();
  });

  it('envoie l’agent gestionnaire et l’agent simple sur le tableau de bord de l’espace agence', async () => {
    expect(await firstValueFrom(service.resolve(null))).toBe('/agency');

    agencyMemberApi.getProfile.mockReturnValueOnce(
      of({ isManager: false, agency: { id: 1, name: 'Immo Meuse (démo)' } }),
    );
    expect(await firstValueFrom(service.resolve(null))).toBe('/agency');
  });

  it('garde l’accueil pour les autres rôles (403) et un agent sans agence (404)', async () => {
    agencyMemberApi.getProfile.mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 403 })));
    expect(await firstValueFrom(service.resolve(null))).toBe('/');

    agencyMemberApi.getProfile.mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 404 })));
    expect(await firstValueFrom(service.resolve(null))).toBe('/');
  });

  it('donne la priorité à un returnUrl explicite sans interroger l’API', async () => {
    expect(await firstValueFrom(service.resolve('/account/profile'))).toBe('/account/profile');
    expect(adminApi.getAccess).not.toHaveBeenCalled();
    expect(agencyMemberApi.getProfile).not.toHaveBeenCalled();
  });

  it('refuse une adresse de retour qui sortirait du site', () => {
    expect(safeReturnUrl('//evil.example')).toBeNull();
    expect(safeReturnUrl('/\\evil.example')).toBeNull();
    expect(safeReturnUrl('https://evil.example')).toBeNull();
    expect(safeReturnUrl('')).toBeNull();
    expect(safeReturnUrl('/agency/team')).toBe('/agency/team');
  });
});

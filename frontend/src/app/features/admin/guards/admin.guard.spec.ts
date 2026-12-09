import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot, UrlTree, provideRouter } from '@angular/router';
import { Observable, firstValueFrom, of, throwError } from 'rxjs';

import { AdminAccessStore } from '../data-access/admin-access.store';
import { ADMIN_ACCESS_DENIED_ROUTE, adminGuard } from './admin.guard';

describe('adminGuard', () => {
  let store: { load: ReturnType<typeof vi.fn> };
  let router: Router;

  const runGuard = async (url = '/admin/administrators'): Promise<boolean | UrlTree> => {
    const result = TestBed.runInInjectionContext(() =>
      adminGuard({} as ActivatedRouteSnapshot, { url } as RouterStateSnapshot),
    );
    return firstValueFrom(result as Observable<boolean | UrlTree>);
  };

  beforeEach(() => {
    store = {
      load: vi.fn(() => of({ id: 1, prenom: 'Camille', nom: 'Moreau', email: 'admin@example.test' })),
    };

    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: AdminAccessStore, useValue: store }],
    });

    router = TestBed.inject(Router);
  });

  it('autorise un administrateur authentifié', async () => {
    expect(await runGuard()).toBe(true);
  });

  it('redirige un utilisateur anonyme (401) vers /login avec returnUrl', async () => {
    store.load.mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 401 })));

    const result = await runGuard('/admin/administrators');
    expect(router.serializeUrl(result as UrlTree)).toBe('/login?returnUrl=%2Fadmin%2Fadministrators');
  });

  it('redirige un utilisateur sans rôle admin (403) vers la page d’accès refusé', async () => {
    store.load.mockReturnValueOnce(
      throwError(() => new HttpErrorResponse({ status: 403, error: { code: 'ADMIN_REQUIRED' } })),
    );

    const result = await runGuard();
    expect(router.serializeUrl(result as UrlTree)).toBe(`${ADMIN_ACCESS_DENIED_ROUTE}?reason=forbidden`);
  });

  it('redirige vers la page d’accès refusé avec reason=error en cas d’erreur serveur', async () => {
    store.load.mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 500 })));

    const result = await runGuard();
    expect(router.serializeUrl(result as UrlTree)).toBe(`${ADMIN_ACCESS_DENIED_ROUTE}?reason=error`);
  });
});

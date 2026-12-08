import { HttpErrorResponse } from '@angular/common/http';

import { TestBed } from '@angular/core/testing';

import {
  ActivatedRouteSnapshot,
  GuardResult,
  Router,
  RouterStateSnapshot,
  UrlTree,
  provideRouter,
} from '@angular/router';

import { Observable, firstValueFrom, isObservable, of, throwError } from 'rxjs';

import { describe, expect, it } from 'vitest';

import { AuthApiService } from '../../auth/data-access/auth-api.service';

import type { AuthenticatedUser } from '../../auth/data-access/auth-session.service';

import { notaryManagementGuard } from './notary-management.guard';

describe('notaryManagementGuard', () => {
  const user: AuthenticatedUser = {
    id: 'test-user',
    email: 'notary@example.com',
  };

  // ==========================================
  // CONFIGURATION DES TESTS
  // ==========================================

  const run = async (response: Observable<AuthenticatedUser>): Promise<GuardResult> => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),

        {
          provide: AuthApiService,

          useValue: {
            getCurrentUser: () => response,
          },
        },
      ],
    });

    const result = TestBed.runInInjectionContext(() =>
      notaryManagementGuard(
        {} as ActivatedRouteSnapshot,

        {
          url: '/notary',
        } as RouterStateSnapshot,
      ),
    );

    return isObservable(result) ? firstValueFrom(result) : await result;
  };

  const url = (result: GuardResult): string =>
    TestBed.inject(Router).serializeUrl(result as UrlTree);

  // ==========================================
  // AUTORISATIONS
  // ==========================================

  it('should allow authorized notaries', async () => {
    const result = await run(
      of({
        ...user,
        canAccessNotaryManagement: true,
      }),
    );

    expect(result).toBe(true);
  });

  it('should deny unauthorized users', async () => {
    const result = await run(
      of({
        ...user,
        canAccessNotaryManagement: false,
      }),
    );

    expect(url(result)).toBe('/notary-access-denied?reason=forbidden');
  });

  it('should deny access when authorization is unavailable', async () => {
    const result = await run(of(user));

    expect(url(result)).toBe('/notary-access-denied?reason=unavailable');
  });

  // ==========================================
  // ERREURS HTTP
  // ==========================================

  it('should redirect anonymous users to login', async () => {
    const result = await run(throwError(() => new HttpErrorResponse({ status: 401 })));

    expect(url(result)).toBe('/login?returnUrl=%2Fnotary');
  });

  it('should handle forbidden responses', async () => {
    const result = await run(throwError(() => new HttpErrorResponse({ status: 403 })));

    expect(url(result)).toBe('/notary-access-denied?reason=forbidden');
  });

  it('should handle technical errors', async () => {
    const result = await run(throwError(() => new HttpErrorResponse({ status: 500 })));

    expect(url(result)).toBe('/notary-access-denied?reason=error');
  });
});

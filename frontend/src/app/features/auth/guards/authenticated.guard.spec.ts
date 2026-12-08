import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, GuardResult, Router, RouterStateSnapshot, UrlTree, provideRouter } from '@angular/router';
import { Observable, firstValueFrom } from 'rxjs';

import { AuthSessionService, AuthSessionStatus } from '../data-access/auth-session.service';
import { authenticatedGuard } from './authenticated.guard';

describe('authenticatedGuard', () => {
  const status = signal<AuthSessionStatus>('idle');
  const run = (): Promise<GuardResult> => {
    const result = TestBed.runInInjectionContext(() =>
      authenticatedGuard({} as ActivatedRouteSnapshot, { url: '/publier-un-bien?draftId=7' } as RouterStateSnapshot),
    ) as Observable<GuardResult>;
    return firstValueFrom(result);
  };
  const url = (result: GuardResult): string => TestBed.inject(Router).serializeUrl(result as UrlTree);

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: AuthSessionService, useValue: { status } }],
    });
  });

  it('envoie un visiteur anonyme à la connexion avec retour sur la page demandée (I8)', async () => {
    status.set('anonymous');

    expect(url(await run())).toBe('/login?returnUrl=%2Fpublier-un-bien%3FdraftId%3D7');
  });

  it('attend la vérification de la session avant de décider', async () => {
    status.set('loading');
    const result = run();

    status.set('authenticated');
    TestBed.tick();

    expect(await result).toBe(true);
  });

  it('laisse s’ouvrir la page si la session ne peut pas être vérifiée', async () => {
    status.set('error');

    expect(await run()).toBe(true);
  });
});

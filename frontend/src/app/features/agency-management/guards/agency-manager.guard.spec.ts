import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, GuardResult, Router, RouterStateSnapshot, UrlTree, provideRouter } from '@angular/router';
import { Observable, firstValueFrom, isObservable, of, throwError } from 'rxjs';

import { AgencyManagementService } from '../data-access/agency-management.service';
import { AgencyProfile } from '../models/agency-profile.model';
import { agencyManagerGuard } from './agency-manager.guard';

describe('agencyManagerGuard', () => {
  const run = async (response: Observable<AgencyProfile>): Promise<GuardResult> => {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: AgencyManagementService, useValue: { getProfile: () => response } }],
    });
    const result = TestBed.runInInjectionContext(() =>
      agencyManagerGuard({} as ActivatedRouteSnapshot, { url: '/agency/properties' } as RouterStateSnapshot),
    );
    return isObservable(result) ? firstValueFrom(result) : (result as GuardResult);
  };
  const url = (result: GuardResult): string => TestBed.inject(Router).serializeUrl(result as UrlTree);

  // UC26 : l'espace de gestion est refusé à un utilisateur connecté qui n'est pas gestionnaire.
  it('refuse un utilisateur non gestionnaire avec une page de refus explicite', async () => {
    const result = await run(throwError(() => new HttpErrorResponse({ status: 403 })));

    expect(url(result)).toBe('/agency-access-denied?reason=forbidden');
  });

  it('envoie un utilisateur non connecté vers la connexion, avec retour sur la page demandée', async () => {
    const result = await run(throwError(() => new HttpErrorResponse({ status: 401 })));

    expect(url(result)).toBe('/login?returnUrl=%2Fagency%2Fproperties');
  });

  it('laisse entrer l’agent gestionnaire de son agence', async () => {
    expect(await run(of({ id: 1 } as AgencyProfile))).toBe(true);
  });
});

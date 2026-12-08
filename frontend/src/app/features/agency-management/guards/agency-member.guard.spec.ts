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

import { AgencyManagementService } from '../data-access/agency-management.service';
import { AgencyMemberService } from '../data-access/agency-member.service';
import { AgencyMemberStore } from '../data-access/agency-member.store';
import { AgencyMemberProfile } from '../models/agency-member-profile.model';
import { agencyManagerGuard } from './agency-manager.guard';
import { agencyMemberGuard } from './agency-member.guard';

describe('agencyMemberGuard', () => {
  const member = (isManager: boolean) =>
    ({ isManager, agency: { id: 1, name: 'Horizon' } }) as AgencyMemberProfile;

  const configure = (response: Observable<AgencyMemberProfile>, managerStatus?: number) =>
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: AgencyMemberService, useValue: { getProfile: () => response } },
        {
          provide: AgencyManagementService,
          useValue: {
            getProfile: () =>
              managerStatus
                ? throwError(() => new HttpErrorResponse({ status: managerStatus }))
                : of({ id: 1, name: 'Horizon' }),
          },
        },
      ],
    });

  const run = async (response: Observable<AgencyMemberProfile>, targetUrl = '/agency'): Promise<GuardResult> => {
    configure(response);
    const result = TestBed.runInInjectionContext(() =>
      agencyMemberGuard(
        {} as ActivatedRouteSnapshot,
        { url: targetUrl } as RouterStateSnapshot,
      ),
    );
    return isObservable(result) ? firstValueFrom(result) : (result as GuardResult);
  };

  const url = (result: GuardResult): string =>
    TestBed.inject(Router).serializeUrl(result as UrlTree);

  // US 26.11 : tout agent rattaché à une agence accède au tableau de bord, annonces, rendez-vous et profil.
  it('laisse entrer un agent simple sur le tableau de bord et garde son profil pour le menu', async () => {
    expect(await run(of(member(false)), '/agency')).toBe(true);
    expect(TestBed.inject(AgencyMemberStore).member()?.agency.name).toBe('Horizon');
  });

  it('envoie un utilisateur sans agence vers la page de refus, comme les autres pages de l’espace', async () => {
    const result = await run(throwError(() => new HttpErrorResponse({ status: 404 })));
    expect(url(result)).toBe('/agency-access-denied?reason=no-agency');
  });

  it('envoie un utilisateur non connecté vers la connexion, avec retour sur la page demandée', async () => {
    const result = await run(throwError(() => new HttpErrorResponse({ status: 401 })), '/agency/profile');
    expect(url(result)).toBe('/login?returnUrl=%2Fagency%2Fprofile');
  });

  it('refuse l’accès direct d’un agent simple aux pages gestionnaire (403 -> reason=forbidden)', async () => {
    configure(of(member(false)), 403);
    const result = TestBed.runInInjectionContext(() =>
      agencyManagerGuard(
        {} as ActivatedRouteSnapshot,
        { url: '/agency/team' } as RouterStateSnapshot,
      ),
    );
    const resolved = isObservable(result) ? await firstValueFrom(result) : (result as GuardResult);
    expect(url(resolved)).toBe('/agency-access-denied?reason=forbidden');
  });
});

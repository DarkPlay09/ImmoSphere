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

import { AgencyMemberService } from '../data-access/agency-member.service';
import { AgencyMemberStore } from '../data-access/agency-member.store';
import { AgencyMemberProfile } from '../models/agency-member-profile.model';
import { agencyHomeGuard, agencyMemberGuard } from './agency-member.guard';

describe('agencyMemberGuard', () => {
  const member = (isManager: boolean) =>
    ({ isManager, agency: { id: 1, name: 'Horizon' } }) as AgencyMemberProfile;

  const configure = (response: Observable<AgencyMemberProfile>) =>
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: AgencyMemberService, useValue: { getProfile: () => response } },
      ],
    });

  const run = async (response: Observable<AgencyMemberProfile>): Promise<GuardResult> => {
    configure(response);
    const result = TestBed.runInInjectionContext(() =>
      agencyMemberGuard(
        {} as ActivatedRouteSnapshot,
        { url: '/agency/profile' } as RouterStateSnapshot,
      ),
    );
    return isObservable(result) ? firstValueFrom(result) : (result as GuardResult);
  };

  const url = (result: GuardResult): string =>
    TestBed.inject(Router).serializeUrl(result as UrlTree);

  // US 26.10 : « Mon profil » est ouverte à tout agent d'une agence, pas seulement au gestionnaire.
  it('laisse entrer un agent simple et garde son profil pour le menu', async () => {
    expect(await run(of(member(false)))).toBe(true);
    expect(TestBed.inject(AgencyMemberStore).member()?.agency.name).toBe('Horizon');
  });

  it('envoie un utilisateur sans agence vers la page de refus, comme les autres pages de l’espace', async () => {
    const result = await run(throwError(() => new HttpErrorResponse({ status: 404 })));
    expect(url(result)).toBe('/agency-access-denied?reason=no-agency');
  });

  it('envoie un utilisateur non connecté vers la connexion, avec retour sur la page demandée', async () => {
    const result = await run(throwError(() => new HttpErrorResponse({ status: 401 })));
    expect(url(result)).toBe('/login?returnUrl=%2Fagency%2Fprofile');
  });

  describe('agencyHomeGuard', () => {
    const home = async (isManager: boolean): Promise<GuardResult> => {
      configure(of(member(isManager)));
      await firstValueFrom(TestBed.inject(AgencyMemberStore).load());
      return TestBed.runInInjectionContext(() =>
        agencyHomeGuard({} as ActivatedRouteSnapshot, { url: '/agency' } as RouterStateSnapshot),
      ) as GuardResult;
    };

    it('envoie l’agent simple sur « Mon profil » au lieu du tableau de bord', async () => {
      expect(url(await home(false))).toBe('/agency/profile');
    });

    it('laisse le gestionnaire sur le tableau de bord', async () => {
      expect(await home(true)).toBe(true);
    });
  });
});

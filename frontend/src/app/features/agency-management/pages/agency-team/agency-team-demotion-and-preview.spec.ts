import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';

import { AuthSessionService } from '../../../auth/data-access/auth-session.service';
import { AgencyProfileStore } from '../../data-access/agency-profile.store';
import { AgencyTeamMembershipService } from '../../data-access/agency-team-membership.service';
import { AgencyTeamService } from '../../data-access/agency-team.service';
import { AgencyTeamMember } from '../../models/agency-team.model';
import { demoteErrorKey } from './agency-team-membership-view';
import { AgencyTeamPageComponent } from './agency-team-page.component';

const CURRENT_MANAGER: AgencyTeamMember = {
  id: 8,
  firstName: 'Noah',
  lastName: 'Lambert',
  photoUrl: null,
  role: 'AGENT_GESTIONNAIRE',
  email: 'noah@example.test',
  phone: '+32 4 111 22 33',
  assignedPropertiesCount: 3,
  status: 'ACTIF',
};

const OTHER_MANAGER: AgencyTeamMember = {
  id: 9,
  firstName: 'Julie',
  lastName: 'Martin',
  photoUrl: null,
  role: 'AGENT_GESTIONNAIRE',
  email: 'julie@example.test',
  phone: '+32 4 222 33 44',
  assignedPropertiesCount: 2,
  status: 'ACTIF',
};

const AGENT: AgencyTeamMember = {
  ...OTHER_MANAGER,
  id: 11,
  firstName: 'Claire',
  lastName: 'Renard',
  role: 'AGENT_IMMOBILIER',
  email: 'claire@example.test',
};

describe('AgencyTeamPageComponent – aperçu membre et retrait du rôle gestionnaire (N4)', () => {
  let fixture: ComponentFixture<AgencyTeamPageComponent>;
  let team: { getTeam: ReturnType<typeof vi.fn> };
  let membership: { demoteManager: ReturnType<typeof vi.fn> };

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;

  beforeEach(async () => {
    team = { getTeam: vi.fn(() => of([CURRENT_MANAGER, OTHER_MANAGER, AGENT])) };
    membership = { demoteManager: vi.fn(() => of({ ...OTHER_MANAGER, role: 'AGENT_IMMOBILIER' })) };

    await TestBed.configureTestingModule({
      imports: [AgencyTeamPageComponent],
      providers: [
        provideRouter([]),
        provideTranslateService({ lang: 'fr' }),
        { provide: AgencyTeamService, useValue: team },
        { provide: AgencyTeamMembershipService, useValue: membership },
        {
          provide: AgencyProfileStore,
          useValue: {
            profile: signal({ name: 'Immo Meuse', services: ['VENTE', 'ESTIMATION'] }),
          },
        },
        {
          provide: AuthSessionService,
          useValue: { user: signal({ email: CURRENT_MANAGER.email, role: 'Agent gestionnaire' }) },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(AgencyTeamPageComponent);
    fixture.detectChanges();
  });

  it('ouvre un aperçu en lecture seule au clic sur l’icône œil sans nouvel appel API', () => {
    const viewButtons = element().querySelectorAll<HTMLButtonElement>('.team-row__action--interactive');
    expect(viewButtons).toHaveLength(3);

    viewButtons[1].click();
    fixture.detectChanges();

    const preview = element().querySelector('app-agency-member-preview-dialog');
    expect(preview?.textContent).toContain('Julie Martin');
    expect(preview?.textContent).toContain('julie@example.test');
    expect(preview?.textContent).toContain('+32 4 222 33 44');
    expect(team.getTeam).toHaveBeenCalledTimes(1);
  });

  it('affiche Retirer le rôle de gestionnaire uniquement pour un autre gestionnaire et appelle l’API après confirmation', () => {
    const triggers = element().querySelectorAll<HTMLButtonElement>('.row-menu__trigger');

    // Ligne 0 : soi-même (gestionnaire) -> pas de bouton de rétrogradation.
    triggers[0].click();
    fixture.detectChanges();
    expect(element().textContent).not.toContain('agencyManagement.demoteManager.menuItem');

    // Ligne 2 : simple agent -> pas de bouton de rétrogradation.
    triggers[2].click();
    fixture.detectChanges();
    expect(element().textContent).not.toContain('agencyManagement.demoteManager.menuItem');

    // Ligne 1 : autre gestionnaire -> affiche le bouton, ouvre confirmation et appelle demoteManager.
    triggers[1].click();
    fixture.detectChanges();
    const demoteMenuItem = Array.from(element().querySelectorAll<HTMLButtonElement>('[role="menuitem"]')).find((btn) =>
      btn.textContent?.includes('agencyManagement.demoteManager.menuItem'),
    );
    expect(demoteMenuItem).toBeDefined();

    demoteMenuItem!.click();
    fixture.detectChanges();
    expect(fixture.componentInstance.memberToDemote()?.id).toBe(OTHER_MANAGER.id);

    fixture.componentInstance.confirmDemotion();
    fixture.detectChanges();

    expect(membership.demoteManager).toHaveBeenCalledWith(OTHER_MANAGER.id);
    expect(fixture.componentInstance.memberToDemote()).toBeNull();
    expect(team.getTeam).toHaveBeenCalledTimes(2);
  });

  it('affiche l’erreur AGENCE_LAST_MANAGER en cas de conflit 409', () => {
    membership.demoteManager.mockReturnValueOnce(
      throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'AGENCE_LAST_MANAGER' } })),
    );

    fixture.componentInstance.askDemotion(OTHER_MANAGER);
    fixture.componentInstance.confirmDemotion();
    fixture.detectChanges();

    expect(fixture.componentInstance.demoteErrorKey()).toBe('agencyManagement.demoteManager.errors.AGENCE_LAST_MANAGER');
    expect(demoteErrorKey(new HttpErrorResponse({ status: 409, error: { code: 'CANNOT_REMOVE_SELF' } }))).toBe(
      'agencyManagement.demoteManager.errors.CANNOT_REMOVE_SELF',
    );
  });
});

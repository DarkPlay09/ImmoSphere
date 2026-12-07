import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';

import { AuthSessionService } from '../../../auth/data-access/auth-session.service';
import { AgencyTeamMembershipService } from '../../data-access/agency-team-membership.service';
import { AgencyTeamService } from '../../data-access/agency-team.service';
import { AgencyTeamMember } from '../../models/agency-team.model';
import { AgencyTeamPageComponent } from './agency-team-page.component';
import { isCurrentUser, removeErrorKey } from './agency-team-membership-view';

const MANAGER: AgencyTeamMember = {
  id: 8,
  firstName: 'Noah',
  lastName: 'Lambert',
  photoUrl: null,
  role: 'AGENT_GESTIONNAIRE',
  email: 'agent.demo@example.test',
  phone: null,
  assignedPropertiesCount: 7,
  status: 'ACTIF',
};

const AGENT: AgencyTeamMember = { ...MANAGER, id: 11, firstName: 'Claire', lastName: 'Renard', role: 'AGENT_IMMOBILIER', email: 'claire@example.test' };

/** Retrait d'un agent depuis le menu « ⋮ » de la page Équipe (UC27). */
describe('AgencyTeamPageComponent – retrait d’un agent', () => {
  let fixture: ComponentFixture<AgencyTeamPageComponent>;
  let team: { getTeam: ReturnType<typeof vi.fn> };
  let membership: { removeAgent: ReturnType<typeof vi.fn> };

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const rowMenu = (index: number): HTMLButtonElement =>
    element().querySelectorAll<HTMLButtonElement>('.row-menu__trigger')[index];
  const openMenuItem = (index: number): HTMLButtonElement => {
    rowMenu(index).click();
    fixture.detectChanges();
    return element().querySelector<HTMLButtonElement>('[role="menuitem"].row-menu__item--danger')!;
  };
  const confirmButton = (): HTMLButtonElement =>
    Array.from(element().querySelectorAll<HTMLButtonElement>('dialog button')).at(-1)!;

  beforeEach(async () => {
    team = { getTeam: vi.fn(() => of([MANAGER, AGENT])) };
    membership = { removeAgent: vi.fn(() => of(undefined)) };
    TestBed.configureTestingModule({
      imports: [AgencyTeamPageComponent],
      providers: [
        provideTranslateService(),
        provideRouter([]),
        { provide: AgencyTeamService, useValue: team },
        { provide: AgencyTeamMembershipService, useValue: membership },
        { provide: AuthSessionService, useValue: { user: signal({ email: 'AGENT.demo@example.test' }) } },
      ],
    });
    fixture = TestBed.createComponent(AgencyTeamPageComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  });

  it('demande une confirmation avant de retirer l’agent, puis recharge l’équipe', () => {
    openMenuItem(1).click();
    fixture.detectChanges();

    expect(membership.removeAgent).not.toHaveBeenCalled();
    expect(fixture.componentInstance.memberToRemove()).toEqual(AGENT);

    confirmButton().click();
    fixture.detectChanges();

    expect(membership.removeAgent).toHaveBeenCalledWith(AGENT.id);
    expect(fixture.componentInstance.memberToRemove()).toBeNull();
    expect(team.getTeam).toHaveBeenCalledTimes(2);
    expect(element().querySelector('[aria-live="polite"].agency-team__sr-only')?.textContent).toContain(
      'agencyManagement.removeAgent.success',
    );
  });

  it('« Annuler » ferme la confirmation sans rien retirer', () => {
    openMenuItem(1).click();
    fixture.detectChanges();

    fixture.componentInstance.cancelRemoval();
    fixture.detectChanges();

    expect(fixture.componentInstance.memberToRemove()).toBeNull();
    expect(membership.removeAgent).not.toHaveBeenCalled();
  });

  it('l’entrée est inactive sur la ligne de l’utilisateur connecté', () => {
    const item = openMenuItem(0);

    expect(item.getAttribute('aria-disabled')).toBe('true');
    item.click();
    fixture.detectChanges();
    expect(fixture.componentInstance.memberToRemove()).toBeNull();
  });

  it('garde la confirmation ouverte avec le message d’un refus', () => {
    membership.removeAgent.mockReturnValue(
      throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'AGENT_HAS_LISTINGS' } })),
    );
    openMenuItem(1).click();
    fixture.detectChanges();

    fixture.componentInstance.confirmRemoval();
    fixture.detectChanges();

    expect(fixture.componentInstance.memberToRemove()).toEqual(AGENT);
    expect(fixture.componentInstance.removeErrorKey()).toBe('agencyManagement.removeAgent.errors.AGENT_HAS_LISTINGS');
  });
});

describe('agency-team-membership-view', () => {
  it('reconnaît la ligne de l’utilisateur connecté sans tenir compte de la casse', () => {
    expect(isCurrentUser(MANAGER, 'Agent.Demo@example.test')).toBe(true);
    expect(isCurrentUser(AGENT, 'agent.demo@example.test')).toBe(false);
    expect(isCurrentUser(AGENT, null)).toBe(false);
  });

  it('traduit les refus du retrait', () => {
    const error = (code: string) => new HttpErrorResponse({ status: 409, error: { code } });
    expect(removeErrorKey(error('CANNOT_REMOVE_SELF'))).toBe('agencyManagement.removeAgent.errors.CANNOT_REMOVE_SELF');
    expect(removeErrorKey(new HttpErrorResponse({ status: 0 }))).toBe('agencyManagement.errors.network');
  });
});

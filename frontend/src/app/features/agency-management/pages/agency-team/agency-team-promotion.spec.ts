import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';

import { AuthSessionService } from '../../../auth/data-access/auth-session.service';
import { promoteFailure } from '../../components/agency-promote-manager-dialog/agency-promote-manager-view';
import { AgencyTeamMembershipService } from '../../data-access/agency-team-membership.service';
import { AgencyTeamService } from '../../data-access/agency-team.service';
import { AgencyTeamMember } from '../../models/agency-team.model';
import { AgencyTeamPageComponent } from './agency-team-page.component';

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
const PROMOTED: AgencyTeamMember = { ...AGENT, role: 'AGENT_GESTIONNAIRE' };

const httpError = (status: number, code?: string): HttpErrorResponse =>
  new HttpErrorResponse({ status, error: code ? { code } : null });

/** « Définir comme gestionnaire » depuis le menu « ⋮ » de la page Équipe (UC27, US 27.3). */
describe('AgencyTeamPageComponent – définir un gestionnaire', () => {
  let fixture: ComponentFixture<AgencyTeamPageComponent>;
  let team: { getTeam: ReturnType<typeof vi.fn> };
  let membership: { promoteToManager: ReturnType<typeof vi.fn> };

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const openPromoteItem = (rowIndex: number): HTMLButtonElement => {
    element().querySelectorAll<HTMLButtonElement>('.row-menu__trigger')[rowIndex].click();
    fixture.detectChanges();
    return element().querySelector<HTMLButtonElement>('[role="menuitem"]')!;
  };
  const askPromotionOfAgent = (): void => {
    openPromoteItem(1).click();
    fixture.detectChanges();
  };
  const dialogButtons = (): HTMLButtonElement[] =>
    Array.from(element().querySelectorAll<HTMLButtonElement>('app-agency-promote-manager-dialog dialog button'));
  const confirmButton = (): HTMLButtonElement => dialogButtons().at(-1)!;
  const announcement = (): string =>
    element().querySelector('[aria-live="polite"].agency-team__sr-only')?.textContent ?? '';

  beforeEach(async () => {
    team = { getTeam: vi.fn(() => of([MANAGER, AGENT])) };
    membership = { promoteToManager: vi.fn(() => of(PROMOTED)) };
    TestBed.configureTestingModule({
      imports: [AgencyTeamPageComponent],
      providers: [
        provideTranslateService(),
        provideRouter([]),
        { provide: AgencyTeamService, useValue: team },
        { provide: AgencyTeamMembershipService, useValue: membership },
        { provide: AuthSessionService, useValue: { user: signal({ email: 'agent.demo@example.test' }) } },
      ],
    });
    fixture = TestBed.createComponent(AgencyTeamPageComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  });

  it('demande une confirmation, puis appelle l’API, annonce le succès et recharge l’équipe', () => {
    askPromotionOfAgent();

    expect(membership.promoteToManager).not.toHaveBeenCalled();
    expect(fixture.componentInstance.memberToPromote()).toEqual(AGENT);

    confirmButton().click();
    fixture.detectChanges();

    expect(membership.promoteToManager).toHaveBeenCalledWith(AGENT.id);
    expect(fixture.componentInstance.memberToPromote()).toBeNull();
    expect(team.getTeam).toHaveBeenCalledTimes(2);
    expect(announcement()).toContain('agencyManagement.promoteManager.success');
  });

  it('« Annuler » ferme la confirmation et conserve le rôle précédent', () => {
    askPromotionOfAgent();

    dialogButtons().at(-2)!.click();
    fixture.detectChanges();

    expect(fixture.componentInstance.memberToPromote()).toBeNull();
    expect(membership.promoteToManager).not.toHaveBeenCalled();
    expect(team.getTeam).toHaveBeenCalledTimes(1);
  });

  it('l’entrée est inactive, avec une explication, pour un agent déjà gestionnaire', () => {
    const item = openPromoteItem(0);

    expect(item.getAttribute('aria-disabled')).toBe('true');
    const hint = element().querySelector(`#${item.getAttribute('aria-describedby')}`);
    expect(hint?.textContent).toContain('agencyManagement.promoteManager.alreadyManagerHint');
    item.click();
    fixture.detectChanges();
    expect(fixture.componentInstance.memberToPromote()).toBeNull();
  });

  it('l’entrée est active pour un agent immobilier et reçoit le focus à l’ouverture du menu', async () => {
    const item = openPromoteItem(1);
    await fixture.whenStable();

    expect(item.getAttribute('aria-disabled')).toBe('false');
    expect(document.activeElement).toBe(item);
  });

  it('un 409 garde la fenêtre ouverte avec le message, bloque la confirmation et recharge l’équipe', () => {
    membership.promoteToManager.mockReturnValue(throwError(() => httpError(409, 'AGENT_ALREADY_MANAGER')));
    askPromotionOfAgent();

    confirmButton().click();
    fixture.detectChanges();

    expect(fixture.componentInstance.memberToPromote()).toEqual(AGENT);
    expect(element().querySelector('app-agency-promote-manager-dialog [role="alert"]')).not.toBeNull();
    expect(confirmButton().disabled).toBe(true);
    expect(team.getTeam).toHaveBeenCalledTimes(2);
  });

  it('une coupure réseau propose « Réessayer » et un nouvel essai peut réussir', () => {
    membership.promoteToManager.mockReturnValueOnce(throwError(() => httpError(0)));
    askPromotionOfAgent();

    confirmButton().click();
    fixture.detectChanges();

    expect(confirmButton().textContent).toContain('agencyManagement.promoteManager.retry');
    confirmButton().click();
    fixture.detectChanges();

    expect(membership.promoteToManager).toHaveBeenCalledTimes(2);
    expect(fixture.componentInstance.memberToPromote()).toBeNull();
  });
});

describe('promoteFailure', () => {
  it('traduit les refus de l’API et dit si un nouvel essai a du sens', () => {
    expect(promoteFailure(httpError(404, 'AGENT_NOT_FOUND'))).toEqual({
      messageKey: 'agencyManagement.promoteManager.errors.AGENT_NOT_FOUND',
      retryable: false,
    });
    expect(promoteFailure(httpError(409, 'AGENT_ALREADY_MANAGER')).retryable).toBe(false);
    expect(promoteFailure(httpError(403, 'AGENCE_MANAGER_REQUIRED')).messageKey).toBe(
      'agencyManagement.errors.AGENCE_MANAGER_REQUIRED',
    );
    expect(promoteFailure(httpError(0))).toEqual({
      messageKey: 'agencyManagement.promoteManager.errors.network',
      retryable: true,
    });
    expect(promoteFailure(httpError(500)).messageKey).toBe('agencyManagement.promoteManager.errors.server');
  });
});

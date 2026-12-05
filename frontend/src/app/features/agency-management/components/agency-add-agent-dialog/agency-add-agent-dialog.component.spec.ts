import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';

import { AgencyTeamMembershipService } from '../../data-access/agency-team-membership.service';
import { AgencyTeamCandidate } from '../../models/agency-team-membership.model';
import { AgencyTeamMember } from '../../models/agency-team.model';
import { AgencyAddAgentDialogComponent, CANDIDATE_SEARCH_DEBOUNCE_MS } from './agency-add-agent-dialog.component';
import { addErrorKey, isSearchableEmail, searchFailureState, stateBeforeSearch } from './agency-add-agent-view';

const CANDIDATE: AgencyTeamCandidate = {
  id: 20,
  firstName: 'Antoine',
  lastName: 'Laurent',
  email: 'agent4.demo@example.test',
  role: 'AGENT_IMMOBILIER',
  status: 'AUCUNE_AGENCE',
};

const MEMBER: AgencyTeamMember = {
  id: 20,
  firstName: 'Antoine',
  lastName: 'Laurent',
  photoUrl: null,
  role: 'AGENT_IMMOBILIER',
  email: CANDIDATE.email,
  phone: null,
  assignedPropertiesCount: 0,
  status: 'ACTIF',
};

const httpError = (status: number, code?: string): HttpErrorResponse =>
  new HttpErrorResponse({ status, error: code ? { code, message: '' } : null });

describe('AgencyAddAgentDialogComponent', () => {
  let fixture: ComponentFixture<AgencyAddAgentDialogComponent>;
  let api: { findCandidate: ReturnType<typeof vi.fn>; addAgent: ReturnType<typeof vi.fn> };

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const submitButton = (): HTMLButtonElement =>
    element().querySelector<HTMLButtonElement>('.add-agent__button--primary')!;
  const type = (value: string): void => {
    const input = element().querySelector<HTMLInputElement>('input[type="email"]')!;
    input.value = value;
    input.dispatchEvent(new Event('input', { bubbles: true }));
    vi.advanceTimersByTime(CANDIDATE_SEARCH_DEBOUNCE_MS);
    fixture.detectChanges();
  };

  beforeEach(() => {
    vi.useFakeTimers();
    api = { findCandidate: vi.fn(() => of(CANDIDATE)), addAgent: vi.fn(() => of(MEMBER)) };
    TestBed.configureTestingModule({
      imports: [AgencyAddAgentDialogComponent],
      providers: [provideTranslateService(), { provide: AgencyTeamMembershipService, useValue: api }],
    });
    fixture = TestBed.createComponent(AgencyAddAgentDialogComponent);
    fixture.componentRef.setInput('agencyName', 'Immo Meuse');
    fixture.detectChanges();
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('cherche une adresse valide après le délai, puis présélectionne le professionnel', () => {
    type('  agent4.demo@example.test ');

    expect(api.findCandidate).toHaveBeenCalledWith('agent4.demo@example.test');
    expect(element().querySelector('.candidate-card__name')?.textContent).toContain('Antoine Laurent');
    expect(element().querySelector<HTMLInputElement>('.candidate-card__checkbox')!.checked).toBe(true);
    expect(submitButton().disabled).toBe(false);
  });

  it('ne lance aucune recherche pour une adresse incomplète et garde l’ajout inactif', () => {
    type('agent4.demo@');

    expect(api.findCandidate).not.toHaveBeenCalled();
    expect(element().querySelector('input')!.getAttribute('aria-invalid')).toBe('true');
    expect(submitButton().disabled).toBe(true);
  });

  it('désélectionner le résultat désactive « Ajouter à l’équipe »', () => {
    type(CANDIDATE.email);
    const checkbox = element().querySelector<HTMLInputElement>('.candidate-card__checkbox')!;

    checkbox.click();
    fixture.detectChanges();

    expect(submitButton().disabled).toBe(true);
  });

  it('retire le résultat dès que l’adresse change, avant la nouvelle recherche', () => {
    type(CANDIDATE.email);
    const input = element().querySelector<HTMLInputElement>('input[type="email"]')!;

    input.value = 'autre@example.test';
    input.dispatchEvent(new Event('input', { bubbles: true }));
    fixture.detectChanges();

    expect(element().querySelector('.candidate-card__name')).toBeNull();
    expect(submitButton().disabled).toBe(true);
  });

  it('affiche l’état vide quand aucun professionnel ne correspond', () => {
    api.findCandidate.mockReturnValue(throwError(() => httpError(404, 'AGENT_NOT_FOUND')));

    type('inconnu@example.test');

    expect(element().querySelector('.add-agent__message')?.textContent).toContain('agencyManagement.addAgent.noResult');
    expect(submitButton().disabled).toBe(true);
  });

  it('un professionnel d’une autre agence ne peut pas être sélectionné', () => {
    api.findCandidate.mockReturnValue(of({ ...CANDIDATE, status: 'AUTRE_AGENCE' }));

    type(CANDIDATE.email);

    expect(element().querySelector('.candidate-card__checkbox')).toBeNull();
    expect(element().querySelector('.candidate-card__blocked')?.textContent).toContain('result.blocked.AUTRE_AGENCE');
    expect(submitButton().disabled).toBe(true);
  });

  it('propose de réessayer après une erreur réseau', () => {
    api.findCandidate.mockReturnValueOnce(throwError(() => httpError(0)));
    type(CANDIDATE.email);
    const retry = element().querySelector<HTMLButtonElement>('.add-agent__button--retry')!;

    retry.click();
    fixture.detectChanges();

    expect(api.findCandidate).toHaveBeenCalledTimes(2);
    expect(element().querySelector('.candidate-card__name')).not.toBeNull();
  });

  it('ajoute le professionnel sélectionné et émet le nouveau membre', () => {
    const added = vi.fn();
    fixture.componentInstance.added.subscribe(added);
    type(CANDIDATE.email);

    submitButton().click();

    expect(api.addAgent).toHaveBeenCalledWith(CANDIDATE.email);
    expect(added).toHaveBeenCalledWith(MEMBER);
  });

  it('affiche le conflit quand un autre gestionnaire a été plus rapide', () => {
    api.addAgent.mockReturnValue(throwError(() => httpError(409, 'AGENT_ALREADY_IN_ANOTHER_AGENCY')));
    type(CANDIDATE.email);
    api.findCandidate.mockReturnValue(of({ ...CANDIDATE, status: 'AUTRE_AGENCE' }));

    submitButton().click();
    fixture.detectChanges();

    expect(element().querySelector('.add-agent__submit-error')?.textContent).toContain('AGENT_ALREADY_IN_ANOTHER_AGENCY');
    expect(submitButton().disabled).toBe(true);
  });

  it('se ferme avec Échap', () => {
    const closed = vi.fn();
    fixture.componentInstance.closed.subscribe(closed);

    element().querySelector('dialog')!.dispatchEvent(new Event('cancel', { cancelable: true }));

    expect(closed).toHaveBeenCalled();
  });
});

describe('agency-add-agent-view', () => {
  it('ne cherche qu’une adresse complète et bornée', () => {
    expect(isSearchableEmail('agent@example.test')).toBe(true);
    expect(isSearchableEmail('agent@example')).toBe(false);
    expect(isSearchableEmail(`${'a'.repeat(250)}@example.test`)).toBe(false);
    expect(stateBeforeSearch('  ')).toEqual({ kind: 'idle' });
  });

  it('traduit les échecs de recherche et d’ajout', () => {
    expect(searchFailureState(httpError(400, 'AGENT_EMAIL_INVALID'))).toEqual({ kind: 'invalid' });
    expect(searchFailureState(httpError(403, 'AGENCE_MANAGER_REQUIRED'))).toEqual({
      kind: 'error',
      messageKey: 'agencyManagement.errors.AGENCE_MANAGER_REQUIRED',
    });
    expect(addErrorKey(httpError(409, 'AGENT_ALREADY_IN_YOUR_AGENCY'))).toBe(
      'agencyManagement.addAgent.errors.AGENT_ALREADY_IN_YOUR_AGENCY',
    );
    expect(addErrorKey(httpError(500))).toBe('agencyManagement.addAgent.errors.server');
  });
});

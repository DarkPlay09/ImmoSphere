import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';

import { AgencyTeamService } from '../../data-access/agency-team.service';
import { AgencyTeamFilters, AgencyTeamMember } from '../../models/agency-team.model';
import { AgencyTeamPageComponent, TEAM_SEARCH_DEBOUNCE_MS } from './agency-team-page.component';
import { emptyStateKeys, loadErrorKey, memberInitials, propertiesCountKey } from './agency-team-view';

const MANAGER: AgencyTeamMember = {
  id: 8,
  firstName: 'Noah',
  lastName: 'Lambert',
  photoUrl: null,
  role: 'AGENT_GESTIONNAIRE',
  email: 'noah.lambert@example.test',
  phone: '+32 4 220 58 70',
  assignedPropertiesCount: 7,
  status: 'ACTIF',
};

const AGENT: AgencyTeamMember = {
  ...MANAGER,
  id: 11,
  firstName: 'Claire',
  lastName: 'Renard',
  role: 'AGENT_IMMOBILIER',
  email: 'claire.renard@example.test',
  assignedPropertiesCount: 1,
  status: 'EN_ATTENTE',
};

describe('AgencyTeamPageComponent', () => {
  let fixture: ComponentFixture<AgencyTeamPageComponent>;
  let api: { getTeam: ReturnType<typeof vi.fn> };

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const rows = (): HTMLTableRowElement[] => Array.from(element().querySelectorAll<HTMLTableRowElement>('tbody tr'));
  const lastFilters = (): AgencyTeamFilters => api.getTeam.mock.calls.at(-1)![0] as AgencyTeamFilters;
  const render = async (): Promise<void> => {
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  };

  beforeEach(() => {
    api = { getTeam: vi.fn(() => of([MANAGER, AGENT])) };
    TestBed.configureTestingModule({
      imports: [AgencyTeamPageComponent],
      providers: [provideTranslateService(), provideRouter([]), { provide: AgencyTeamService, useValue: api }],
    });
    fixture = TestBed.createComponent(AgencyTeamPageComponent);
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('affiche une ligne par agent de l’équipe', async () => {
    await render();

    expect(api.getTeam).toHaveBeenCalledWith({ query: '', role: null });
    expect(rows().length).toBe(2);
    expect(rows()[0].textContent).toContain('Noah Lambert');
    expect(rows()[0].textContent).toContain('noah.lambert@example.test');
    expect(rows()[1].querySelector('th')?.textContent).toContain('Claire Renard');
  });

  it("n'affiche aucun bouton d'action indisponible dans la colonne Actions", async () => {
    await render();

    for (const row of rows()) {
      expect(row.querySelector('.team-row__actions [aria-disabled="true"]')).toBeNull();
      expect(row.querySelector('.team-row__actions img[src*="edit.svg"]')).toBeNull();
      expect(row.querySelectorAll('.team-row__action--interactive')).toHaveLength(1);
      expect(row.querySelector('app-agency-team-row-menu')).not.toBeNull();
    }
  });

  it('relie la pastille « N biens » aux annonces de l’agent, sauf sans bien', async () => {
    api.getTeam.mockReturnValue(of([MANAGER, { ...AGENT, assignedPropertiesCount: 0 }]));

    await render();

    const link = rows()[0].querySelector<HTMLAnchorElement>('a.team-row__properties');
    expect(link?.getAttribute('href')).toBe('/agency/properties?agent=8');
    expect(link?.getAttribute('aria-label')).toBe('agencyManagement.team.properties.link');
    expect(rows()[1].querySelector('a.team-row__properties')).toBeNull();
    expect(rows()[1].querySelector('.team-row__properties')).not.toBeNull();
  });

  it('n’interroge l’API qu’après le délai de saisie, avec la recherche', async () => {
    await render();
    vi.useFakeTimers();
    const search = element().querySelector<HTMLInputElement>('#agency-team-search')!;

    for (const value of ['r', 're', 'ren']) {
      search.value = value;
      search.dispatchEvent(new Event('input', { bubbles: true }));
    }
    fixture.detectChanges();
    expect(api.getTeam).toHaveBeenCalledTimes(1);

    vi.advanceTimersByTime(TEAM_SEARCH_DEBOUNCE_MS);
    fixture.detectChanges();
    TestBed.tick();

    expect(api.getTeam).toHaveBeenCalledTimes(2);
    expect(lastFilters()).toEqual({ query: 'ren', role: null });
  });

  it('filtre par rôle dès le choix dans la liste', async () => {
    await render();
    const select = element().querySelector<HTMLSelectElement>('#agency-team-role')!;

    select.value = 'AGENT_IMMOBILIER';
    select.dispatchEvent(new Event('change'));
    await render();

    expect(lastFilters()).toEqual({ query: '', role: 'AGENT_IMMOBILIER' });
  });

  it('affiche l’état vide quand l’agence n’a aucun agent', async () => {
    api.getTeam.mockReturnValue(of([]));

    await render();

    expect(element().querySelector('table')).toBeNull();
    expect(element().textContent).toContain('agencyManagement.team.empty.title');
  });

  it('affiche l’erreur puis recharge avec « Réessayer »', async () => {
    api.getTeam.mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 500 })));

    await render();
    expect(element().textContent).toContain('agencyManagement.team.errors.load');

    element().querySelector<HTMLButtonElement>('.agency-team__retry')!.click();
    await render();

    expect(api.getTeam).toHaveBeenCalledTimes(2);
    expect(rows().length).toBe(2);
  });
});

describe('agency-team-view', () => {
  it('calcule les initiales à partir des deux premiers mots qui contiennent des lettres', () => {
    expect(memberInitials({ ...MANAGER, firstName: 'Jean-Luc', lastName: "d'Ardenne Martin" })).toBe('JD');
  });

  it('choisit le libellé du nombre de biens', () => {
    expect(propertiesCountKey(0)).toBe('agencyManagement.team.properties.zero');
    expect(propertiesCountKey(1)).toBe('agencyManagement.team.properties.one');
    expect(propertiesCountKey(10)).toBe('agencyManagement.team.properties.other');
  });

  it('distingue l’équipe vide de la recherche sans résultat', () => {
    expect(emptyStateKeys({ query: '', role: null }).title).toBe('agencyManagement.team.empty.title');
    expect(emptyStateKeys({ query: 'x', role: null }).title).toBe('agencyManagement.team.noResult.title');
    expect(emptyStateKeys({ query: '', role: 'AGENT_IMMOBILIER' }).title).toBe('agencyManagement.team.noResult.title');
  });

  it('traduit les codes de l’espace de gestion et les pannes réseau', () => {
    const forbidden = new HttpErrorResponse({ status: 403, error: { code: 'AGENCE_MANAGER_REQUIRED' } });

    expect(loadErrorKey(forbidden)).toBe('agencyManagement.errors.AGENCE_MANAGER_REQUIRED');
    expect(loadErrorKey(new HttpErrorResponse({ status: 0 }))).toBe('agencyManagement.team.errors.network');
    expect(loadErrorKey(new Error('boom'))).toBe('agencyManagement.team.errors.load');
  });
});

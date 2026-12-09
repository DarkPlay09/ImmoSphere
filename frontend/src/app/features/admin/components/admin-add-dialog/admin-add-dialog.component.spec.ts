import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';

import { AdminApiService } from '../../data-access/admin-api.service';
import type { AdminAccount, AdminCandidate } from '../../models/admin.model';
import {
  ADMIN_CANDIDATE_SEARCH_DEBOUNCE_MS,
  AdminAddDialogComponent,
} from './admin-add-dialog.component';

const ELIGIBLE: AdminCandidate = {
  id: 3,
  prenom: 'Emma',
  nom: 'Dubois',
  email: 'emma@example.test',
  rolePrincipal: 'Client',
  estDejaAdministrateur: false,
  estEligible: true,
  raisonIneligibilite: null,
};

const PRO_USER: AdminCandidate = {
  id: 4,
  prenom: 'Noah',
  nom: 'Lambert',
  email: 'noah@example.test',
  rolePrincipal: 'Agent immobilier',
  estDejaAdministrateur: false,
  estEligible: false,
  raisonIneligibilite: 'ACCOUNT_ALREADY_HAS_ROLE',
};

const GRANTED: AdminAccount = {
  id: 3,
  prenom: 'Emma',
  nom: 'Dubois',
  email: 'emma@example.test',
  dateAttribution: '2026-12-09T10:00:00Z',
  statut: 'active',
  estUtilisateurCourant: false,
};

describe('AdminAddDialogComponent', () => {
  let fixture: ComponentFixture<AdminAddDialogComponent>;
  let api: { searchCandidates: ReturnType<typeof vi.fn>; grantAdministrator: ReturnType<typeof vi.fn> };

  const root = (): HTMLElement => fixture.nativeElement as HTMLElement;

  beforeEach(async () => {
    vi.useFakeTimers();
    api = {
      searchCandidates: vi.fn(() => of([ELIGIBLE, PRO_USER])),
      grantAdministrator: vi.fn(() => of(GRANTED)),
    };

    await TestBed.configureTestingModule({
      imports: [AdminAddDialogComponent],
      providers: [provideTranslateService(), { provide: AdminApiService, useValue: api }],
    }).compileComponents();

    fixture = TestBed.createComponent(AdminAddDialogComponent);
    fixture.detectChanges();
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('recherche les candidats, désactive les comptes pro et exige une confirmation avant d’attribuer', () => {
    const addedSpy = vi.fn();
    fixture.componentInstance.added.subscribe(addedSpy);

    const input = root().querySelector<HTMLInputElement>('#admin-candidate-search')!;
    input.value = 'example';
    input.dispatchEvent(new Event('input'));

    vi.advanceTimersByTime(ADMIN_CANDIDATE_SEARCH_DEBOUNCE_MS);
    fixture.detectChanges();

    expect(api.searchCandidates).toHaveBeenCalledWith('example');

    const options = root().querySelectorAll<HTMLButtonElement>('.add-admin__candidate');
    expect(options.length).toBe(2);
    expect(options[0].disabled).toBe(false);
    expect(options[1].disabled).toBe(true);

    // Sélection puis passage à l'étape de confirmation (pas encore d'appel POST).
    options[0].click();
    fixture.detectChanges();
    const continueBtn = root().querySelector<HTMLButtonElement>('.add-admin__btn--primary')!;
    continueBtn.click();
    fixture.detectChanges();

    expect(api.grantAdministrator).not.toHaveBeenCalled();
    expect(root().querySelector('.add-admin__confirm-box')).not.toBeNull();

    // Confirmation explicite -> appel POST.
    const confirmBtn = root().querySelector<HTMLButtonElement>('.add-admin__btn--primary')!;
    confirmBtn.click();
    fixture.detectChanges();

    expect(api.grantAdministrator).toHaveBeenCalledWith(3);
    expect(addedSpy).toHaveBeenCalledWith(GRANTED);
  });

  it('affiche le message d’erreur ACCOUNT_ALREADY_HAS_ROLE si l’API refuse en 409', () => {
    api.grantAdministrator.mockReturnValueOnce(
      throwError(
        () => new HttpErrorResponse({ status: 409, error: { code: 'ACCOUNT_ALREADY_HAS_ROLE', message: '' } }),
      ),
    );

    fixture.componentInstance.selectCandidate(ELIGIBLE);
    fixture.componentInstance.askConfirmation();
    fixture.componentInstance.confirmGrant();
    fixture.detectChanges();

    expect(fixture.componentInstance.submitErrorKey()).toBe(
      'admin.administrators.addDialog.errors.accountAlreadyHasRole',
    );
  });
});

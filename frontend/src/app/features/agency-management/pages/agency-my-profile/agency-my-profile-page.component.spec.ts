import { HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';

import { AuthApiService } from '../../../auth/data-access/auth-api.service';
import { AuthSessionService } from '../../../auth/data-access/auth-session.service';
import { AgencyMemberService } from '../../data-access/agency-member.service';
import { AgencyMemberStore } from '../../data-access/agency-member.store';
import { AgencyMemberProfile } from '../../models/agency-member-profile.model';
import { AgencyMyProfilePageComponent } from './agency-my-profile-page.component';

const MEMBER: AgencyMemberProfile = {
  givenName: 'Thomas',
  name: 'Dupont',
  email: 'thomas.dupont@horizon-immo.be',
  emailVerified: true,
  phoneNumber: '+3242205870',
  photoUrl: null,
  isManager: false,
  enterpriseNumber: 'BE0451.829.304',
  approvalNumber: 'IPI-501201',
  agency: { id: 3, name: 'Horizon Immo Liège', ipiNumber: '508.214', logoUrl: null },
  stats: { activeListings: 24, visitsThisMonth: 42, averageRating: 4.9, reviewCount: 12 },
};

describe('AgencyMyProfilePageComponent', () => {
  let fixture: ComponentFixture<AgencyMyProfilePageComponent>;
  let api: { updateProfile: ReturnType<typeof vi.fn>; changePassword: ReturnType<typeof vi.fn> };

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const input = (id: string): HTMLInputElement =>
    element().querySelector<HTMLInputElement>(`#${id}`)!;
  const type = (id: string, value: string): void => {
    input(id).value = value;
    input(id).dispatchEvent(new Event('input', { bubbles: true }));
    fixture.detectChanges();
  };
  const blur = (id: string): void => {
    input(id).dispatchEvent(new Event('blur'));
    fixture.detectChanges();
  };
  const saveBar = (): HTMLElement | null => element().querySelector('app-agency-profile-save-bar');
  const submit = (): void => {
    element().querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    fixture.detectChanges();
  };
  const fillPassword = (current: string, next: string, confirmation = next): void => {
    type('agency-profile-currentPassword', current);
    type('agency-profile-newPassword', next);
    type('agency-profile-confirmation', confirmation);
  };

  beforeEach(() => {
    api = {
      updateProfile: vi.fn((request) => of({ id: 'user-1', ...request })),
      changePassword: vi.fn(() => of(undefined)),
    };
    TestBed.configureTestingModule({
      imports: [AgencyMyProfilePageComponent],
      providers: [
        provideHttpClient(),
        provideTranslateService(),
        { provide: AuthApiService, useValue: api },
        { provide: AuthSessionService, useValue: { updateCurrentUser: vi.fn() } },
        { provide: AgencyMemberService, useValue: { getProfile: () => of(MEMBER) } },
      ],
    });
    TestBed.inject(AgencyMemberStore).load().subscribe();
    fixture = TestBed.createComponent(AgencyMyProfilePageComponent);
    fixture.detectChanges();
  });

  it('affiche le bandeau de l’agent avec le numéro IPI de l’agence et ses chiffres', () => {
    const banner = element().querySelector('app-agency-profile-banner')!.textContent!;

    expect(banner).toContain('Thomas Dupont');
    expect(banner).toContain('Horizon Immo Liège');
    expect(banner).toContain('agencyManagement.myProfile.banner.ipi');
    expect(banner).toContain('24');
    expect(banner).toContain('42');
    expect(banner).toContain('4,9');
  });

  it('pré-remplit le formulaire et affiche l’e-mail vérifié en lecture seule', () => {
    expect(input('agency-profile-given-name').value).toBe('Thomas');
    expect(input('agency-profile-phone').value).toBe('+3242205870');
    expect(input('agency-profile-email').readOnly).toBe(true);
    expect(element().querySelector('.profile-card__verified')).not.toBeNull();
  });

  it('ne montre la barre d’enregistrement qu’après une vraie modification', () => {
    expect(saveBar()).toBeNull();

    type('agency-profile-given-name', 'Tom');
    expect(saveBar()).not.toBeNull();

    type('agency-profile-given-name', ' Thomas ');
    expect(saveBar()).toBeNull();
  });

  it('« Annuler » remet les valeurs enregistrées et vide le mot de passe', () => {
    type('agency-profile-name', 'Durand');
    type('agency-profile-currentPassword', 'Actuel-1a');

    saveBar()!.querySelector<HTMLButtonElement>('button[type="button"]')!.click();
    fixture.detectChanges();

    expect(input('agency-profile-name').value).toBe('Dupont');
    expect(input('agency-profile-currentPassword').value).toBe('');
    expect(saveBar()).toBeNull();
  });

  it('enregistre seulement les coordonnées modifiées, avec l’e-mail enregistré, puis confirme', () => {
    type('agency-profile-phone', '+32 471 23 45 67');
    submit();

    expect(api.updateProfile).toHaveBeenCalledWith({
      givenName: 'Thomas',
      name: 'Dupont',
      email: MEMBER.email,
      phoneNumber: '+32 471 23 45 67',
      enterpriseNumber: 'BE0451.829.304',
      approvalNumber: 'IPI-501201',
    });
    expect(api.changePassword).not.toHaveBeenCalled();
    expect(element().querySelector('app-alert[tone="success"]')).not.toBeNull();
    expect(saveBar()).toBeNull();
    expect(TestBed.inject(AgencyMemberStore).member()?.phoneNumber).toBe('+32 471 23 45 67');
  });

  it('refuse un prénom vide, un agrément vide et un téléphone mal formé', () => {
    type('agency-profile-given-name', '   ');
    type('agency-profile-phone', '12');
    type('agency-profile-enterprise-number', '  ');
    type('agency-profile-approval-number', '');
    submit();

    expect(api.updateProfile).not.toHaveBeenCalled();
    expect(element().querySelector('#agency-profile-given-name-error')).not.toBeNull();
    expect(element().querySelector('#agency-profile-phone-error')).not.toBeNull();
    expect(element().querySelector('#agency-profile-enterprise-number-error')).toBeNull();
    expect(element().querySelector('#agency-profile-approval-number-error')).not.toBeNull();
    expect(input('agency-profile-phone').getAttribute('aria-invalid')).toBe('true');
    expect(input('agency-profile-enterprise-number').getAttribute('aria-invalid')).toBe('false');
    expect(input('agency-profile-approval-number').getAttribute('aria-invalid')).toBe('true');
  });

  it('change le mot de passe sans toucher aux coordonnées, puis vide les champs', () => {
    fillPassword('Actuel-1a', 'Nouveau-mdp9');
    submit();

    expect(api.updateProfile).not.toHaveBeenCalled();
    expect(api.changePassword).toHaveBeenCalledWith({
      currentPassword: 'Actuel-1a',
      newPassword: 'Nouveau-mdp9',
    });
    expect(input('agency-profile-newPassword').value).toBe('');
  });

  it('bloque un nouveau mot de passe hors règles ou une confirmation différente', () => {
    fillPassword('Actuel-1a', 'faible', 'autre');
    blur('agency-profile-newPassword');
    blur('agency-profile-confirmation');
    submit();

    expect(api.changePassword).not.toHaveBeenCalled();
    expect(element().querySelector('#agency-profile-newPassword-error')).not.toBeNull();
    expect(element().querySelector('#agency-profile-confirmation-error')).not.toBeNull();
  });

  it('signale un mot de passe actuel incorrect sous le champ, sans perdre la saisie', () => {
    api.changePassword.mockReturnValue(
      throwError(
        () => new HttpErrorResponse({ status: 400, error: { code: 'CURRENT_PASSWORD_INCORRECT' } }),
      ),
    );
    fillPassword('Faux-1a', 'Nouveau-mdp9');
    submit();

    expect(element().querySelector('#agency-profile-currentPassword-error')).not.toBeNull();
    expect(input('agency-profile-newPassword').value).toBe('Nouveau-mdp9');
    expect(saveBar()).not.toBeNull();
  });

  it('garde la saisie et affiche un message si l’API échoue', () => {
    api.updateProfile.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 0 })));
    type('agency-profile-name', 'Durand');
    submit();

    expect(input('agency-profile-name').value).toBe('Durand');
    expect(element().querySelector('app-alert[tone="danger"]')).not.toBeNull();
    expect(saveBar()).not.toBeNull();
  });
});

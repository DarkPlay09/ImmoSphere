import { Location } from '@angular/common';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of } from 'rxjs';

import { AuthApiService } from '../../data-access/auth-api.service';
import { ResetPasswordComponent } from './reset-password.component';

describe('ResetPasswordComponent', () => {
  let fixture: ComponentFixture<ResetPasswordComponent>;
  let component: ResetPasswordComponent;
  let router: Router;

  const apiService = {
    postResetPassword: vi.fn(() => of(void 0)),
  };

  const location = {
    getState: vi.fn<() => { email?: string; code?: string }>(() => ({
      email: 'test@example.be',
      code: '123456',
    })),
  };

  async function createComponent(
    state: { email?: string; code?: string } = {
      email: 'test@example.be',
      code: '123456',
    },
  ): Promise<void> {
    location.getState.mockReturnValue(state);
    fixture = TestBed.createComponent(ResetPasswordComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  }

  beforeEach(async () => {
    vi.clearAllMocks();

    await TestBed.configureTestingModule({
      imports: [ResetPasswordComponent],
      providers: [
        provideRouter([]),
        provideTranslateService({ lang: 'fr', fallbackLang: 'fr' }),
        { provide: AuthApiService, useValue: apiService },
        { provide: Location, useValue: location },
      ],
    }).compileComponents();

    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    await createComponent();
  });

  function fillPasswords(password: string, confirmation = password): void {
    component.form.setValue({ password, confirmPassword: confirmation });
  }

  it('reconnaît un code de réinitialisation reçu par navigation', () => {
    expect(component.email).toBe('test@example.be');
    expect(component.code).toBe('123456');
    expect(component.hasResetCode).toBe(true);
  });

  it('refuse un formulaire vide', () => {
    component.submit();

    expect(component.form.invalid).toBe(true);
    expect(component.attemptedSubmit()).toBe(true);
    expect(apiService.postResetPassword).not.toHaveBeenCalled();
  });

  it.each(['Abc123', 'password123', 'PASSWORD123', 'PasswordSansChiffre'])(
    'refuse le mot de passe invalide %s',
    (password) => {
      fillPasswords(password);
      expect(component.form.controls.password.invalid).toBe(true);
    },
  );

  it('accepte un mot de passe respectant les critères', () => {
    fillPasswords('ValidPassword123');

    expect(component.form.valid).toBe(true);
    expect(component.passwordRules).toEqual({
      minLength: true,
      upper: true,
      lower: true,
      digit: true,
    });
  });

  it('refuse deux mots de passe différents', () => {
    fillPasswords('ValidPassword123', 'AutrePassword456');
    component.submit();

    expect(component.form.hasError('passwordMismatch')).toBe(true);
    expect(component.showPasswordMismatch()).toBe(true);
    expect(apiService.postResetPassword).not.toHaveBeenCalled();
  });

  it('gère indépendamment la visibilité des deux champs', () => {
    component.togglePasswordVisibility();
    component.toggleConfirmationVisibility();

    expect(component.isPasswordVisible()).toBe(true);
    expect(component.isConfirmationVisible()).toBe(true);
  });

  it('envoie le nouveau mot de passe puis retourne à la connexion', () => {
    fillPasswords('ValidPassword123');
    component.submit();

    expect(apiService.postResetPassword).toHaveBeenCalledWith({
      email: 'test@example.be',
      code: '123456',
      newPassword: 'ValidPassword123',
    });
    expect(router.navigate).toHaveBeenCalledWith(['/login']);
  });

  it('refuse les informations de navigation incomplètes', async () => {
    fixture.destroy();
    await createComponent({ email: 'test@example.be' });
    fillPasswords('ValidPassword123');
    component.submit();

    expect(component.hasResetCode).toBe(false);
    expect(apiService.postResetPassword).not.toHaveBeenCalled();
  });
});

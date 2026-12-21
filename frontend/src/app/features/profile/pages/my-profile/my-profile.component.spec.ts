import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';

import { AuthApiService } from '../../../auth/data-access/auth-api.service';
import { AuthSessionService } from '../../../auth/data-access/auth-session.service';
import type { AuthenticatedUser } from '../../../auth/data-access/auth-session.service';
import { NotaryProfileApiService } from '../../data-access/notary-profile-api.service';
import { MyProfileComponent } from './my-profile.component';

const initialUser: AuthenticatedUser = {
  id: 'user-1',
  givenName: 'Camille',
  name: 'Dupont',
  email: 'camille@example.be',
  phoneNumber: '+32 471 12 34 56',
};

describe('MyProfileComponent', () => {
  let fixture: ComponentFixture<MyProfileComponent>;
  let component: MyProfileComponent;
  let user = signal<AuthenticatedUser | null>(initialUser);
  let updateProfile = vi.fn();
  let requestEmailChange = vi.fn();
  let updateCurrentUser = vi.fn();
  let router: Router;

  beforeEach(async () => {
    user = signal<AuthenticatedUser | null>(initialUser);
    updateProfile = vi.fn();
    requestEmailChange = vi.fn();
    updateCurrentUser = vi.fn((updated: AuthenticatedUser) => user.set(updated));

    await TestBed.configureTestingModule({
      imports: [MyProfileComponent],
      providers: [
        provideRouter([]),
        provideTranslateService({ lang: 'fr', fallbackLang: 'fr' }),
        { provide: AuthApiService, useValue: { updateProfile, requestEmailChange } },
        { provide: NotaryProfileApiService, useValue: {
          getProfile: () => of(null), getProvinces: () => of([{ id: 1, name: 'Liège' }]),
          getVerificationRequests: () => of([]),
        } },
        { provide: AuthSessionService, useValue: { user, updateCurrentUser, clear: vi.fn() } },
      ],
    }).compileComponents();

    router = TestBed.inject(Router);
    fixture = TestBed.createComponent(MyProfileComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('affiche les informations professionnelles uniquement pour le notaire', () => {
    user.set({ ...initialUser, role: 'Client' });
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('app-notary-profile')).toBeNull();
    user.set({ ...initialUser, role: 'Notaire' });
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('app-notary-profile')).not.toBeNull();
    expect(fixture.nativeElement.querySelector('.notary-profile__verification')).toBeNull();
    user.set({ ...initialUser, role: 'Administrateur' });
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('app-notary-profile')).toBeNull();
    expect(fixture.nativeElement.querySelector('app-notary-verification')).toBeNull();
  });

  it('affiche Mon profil sans les alertes pour un administrateur et conserve les alertes pour les autres rôles', () => {
    user.set({ ...initialUser, role: 'Client' });
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('app-filter-tabs')).not.toBeNull();
    expect(fixture.nativeElement.textContent).toContain('profile.title');

    user.set({ ...initialUser, role: 'Administrateur' });
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('app-filter-tabs')).toBeNull();
    expect(fixture.nativeElement.textContent).toContain('admin.profile.title');
    expect(fixture.nativeElement.textContent).toContain('admin.profile.description');
    expect(fixture.nativeElement.textContent).not.toContain('profile.tabs.alerts');
  });

  it('affiche le rappel vert uniquement pour un compte notaire vérifié, même sans adresse', () => {
    const badge = () => fixture.nativeElement.querySelector(
      'app-notary-profile app-alert .alert[data-tone="success"]',
    );
    user.set({ ...initialUser, role: 'Notaire', isVerified: true });
    fixture.detectChanges();
    expect(badge()?.textContent).toContain('profile.notary.accountVerified');

    user.set({ ...initialUser, role: 'Notaire', isVerified: false });
    fixture.detectChanges();
    expect(badge()).toBeNull();

    user.set({ ...initialUser, role: 'Client', isVerified: true });
    fixture.detectChanges();
    expect(badge()).toBeNull();
  });

  it('préremplit les données du compte connecté', () => {
    expect(component.form.getRawValue()).toEqual({
      givenName: initialUser.givenName,
      name: initialUser.name,
      email: initialUser.email,
      phoneNumber: initialUser.phoneNumber,
      enterpriseNumber: '',
      approvalNumber: '',
    });
  });

  it('exige le téléphone et l’agrément mais pas le BCE pour un compte agent', () => {
    user.set({
      ...initialUser,
      role: 'Agent immobilier',
      phoneNumber: '',
      enterpriseNumber: '',
      approvalNumber: '',
    });
    const agentFixture = TestBed.createComponent(MyProfileComponent);
    agentFixture.detectChanges();
    const agentComponent = agentFixture.componentInstance;

    agentComponent.save();

    expect(updateProfile).not.toHaveBeenCalled();
    expect(agentComponent.showError('phoneNumber')).toBe(true);
    expect(agentComponent.showError('enterpriseNumber')).toBe(false);
    expect(agentComponent.showError('approvalNumber')).toBe(true);
    agentFixture.destroy();
  });

  it('refuse un nom vide après suppression des espaces', () => {
    component.form.controls.name.setValue('   ');
    component.save();
    expect(component.showError('name')).toBe(true);
    expect(updateProfile).not.toHaveBeenCalled();
  });

  it('refuse un e-mail invalide', () => {
    component.form.controls.email.setValue('email-invalide');
    component.save();
    expect(component.showError('email')).toBe(true);
    expect(updateProfile).not.toHaveBeenCalled();
  });

  it('refuse un téléphone invalide lorsqu’il est renseigné', () => {
    component.form.controls.phoneNumber.setValue('abc');
    component.save();
    expect(component.showError('phoneNumber')).toBe(true);
    expect(updateProfile).not.toHaveBeenCalled();
  });

  it('met à jour la session seulement après une réponse de succès', () => {
    const updated = { ...initialUser, name: 'Durand' };
    updateProfile.mockReturnValue(of(updated));
    component.form.controls.name.setValue('Durand');
    component.save();
    expect(updateProfile).toHaveBeenCalledWith({
      givenName: initialUser.givenName,
      name: 'Durand',
      email: initialUser.email,
      phoneNumber: initialUser.phoneNumber,
    });
    expect(updateCurrentUser).toHaveBeenCalledWith(updated);
    expect(component.saved()).toBe(true);
  });

  it('ne confirme pas une sauvegarde refusée par le serveur', () => {
    updateProfile.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 409 })));
    component.save();
    expect(component.errorKey()).toBe('profile.errors.emailExists');
    expect(component.saved()).toBe(false);
    expect(updateCurrentUser).not.toHaveBeenCalled();
  });

  it('garde l’adresse de connexion actuelle jusqu’à la confirmation du code', () => {
    const updated = { ...initialUser, email: 'nouvelle@example.be' };
    requestEmailChange.mockReturnValue(of(undefined));
    updateProfile
      .mockReturnValueOnce(throwError(() => new HttpErrorResponse({
        status: 400,
        error: { code: 'EMAIL_CHANGE_INVALID_TOKEN' },
      })))
      .mockReturnValueOnce(of(updated));
    component.form.controls.email.setValue(updated.email);

    component.save();
    expect(requestEmailChange).toHaveBeenCalledWith(updated.email);
    expect(component.pendingEmail()).toBe(updated.email);
    expect(updateProfile).not.toHaveBeenCalled();

    component.emailChangeCode.setValue('12345');
    component.save();
    expect(updateProfile).not.toHaveBeenCalled();
    expect(component.errorKey()).toBe('profile.emailChange.required');

    component.emailChangeCode.setValue('123456');
    component.save();
    expect(component.errorKey()).toBe('profile.emailChange.invalidCode');
    expect(user()?.email).toBe(initialUser.email);

    component.emailChangeCode.setValue('012345');
    component.save();
    expect(updateProfile).toHaveBeenLastCalledWith(expect.objectContaining({
      email: updated.email,
      emailChangeCode: '012345',
    }));
    expect(updateCurrentUser).toHaveBeenCalledWith(updated);
    expect(component.pendingEmail()).toBeNull();
  });

  it('redirige vers forgot-password avec l’adresse enregistrée', () => {
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    component.form.controls.email.setValue('non-enregistre@example.be');
    component.changePassword();
    expect(navigate).toHaveBeenCalledWith(['/forgot-password'], {
      state: { email: initialUser.email },
    });
  });

  it('ne conserve pas les modifications non enregistrées', () => {
    component.form.controls.name.setValue('Non enregistré');
    fixture.destroy();
    const nextFixture = TestBed.createComponent(MyProfileComponent);
    nextFixture.detectChanges();
    expect(nextFixture.componentInstance.form.controls.name.value).toBe(initialUser.name);
    expect(updateProfile).not.toHaveBeenCalled();
    nextFixture.destroy();
  });
});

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
  let updateCurrentUser = vi.fn();
  let router: Router;

  beforeEach(async () => {
    user = signal<AuthenticatedUser | null>(initialUser);
    updateProfile = vi.fn();
    updateCurrentUser = vi.fn((updated: AuthenticatedUser) => user.set(updated));

    await TestBed.configureTestingModule({
      imports: [MyProfileComponent],
      providers: [
        provideRouter([]),
        provideTranslateService({ lang: 'fr', fallbackLang: 'fr' }),
        { provide: AuthApiService, useValue: { updateProfile } },
        { provide: AuthSessionService, useValue: { user, updateCurrentUser, clear: vi.fn() } },
      ],
    }).compileComponents();

    router = TestBed.inject(Router);
    fixture = TestBed.createComponent(MyProfileComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('préremplit les données du compte connecté', () => {
    expect(component.form.getRawValue()).toEqual({
      givenName: initialUser.givenName,
      name: initialUser.name,
      email: initialUser.email,
      phoneNumber: initialUser.phoneNumber,
    });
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

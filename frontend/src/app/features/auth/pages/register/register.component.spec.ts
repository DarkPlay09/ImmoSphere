/**
 import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of, Subject, throwError } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';

import { RegisterComponent } from './register.component';
import { AuthApiService } from '../../data-access/auth-api.service';

describe('RegisterComponent', () => {
  let component: RegisterComponent;

  const apiMock = {
    postRegisterForm: vi.fn(),
  };

  beforeEach(async () => {
    vi.resetAllMocks();

    apiMock.postRegisterForm.mockReturnValue(of(undefined));

    await TestBed.configureTestingModule({
      imports: [RegisterComponent],
      providers: [
        provideRouter([]),
        provideTranslateService({
          lang: 'fr',
          fallbackLang: 'fr',
        }),
        {
          provide: AuthApiService,
          useValue: apiMock,
        },
      ],
    }).compileComponents();

    vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    const fixture = TestBed.createComponent(RegisterComponent);

    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  function fillValidForm(): void {
    component.form.patchValue({
      givenName: ' Marc ',
      name: ' Lambert ',
      email: 'marc@example.be',
      password: 'Validpass123',
      confirmPassword: 'Validpass123',
      conditions: true,
    });
  }

  it('refuse un formulaire vide', () => {
    const requests: RegistrationFormValue[] = [];
    component.registerRequested.subscribe((value) => requests.push(value));

    component.submit();

    expect(component.form.invalid).toBe(true);
    expect(component.attemptedSubmit()).toBe(true);
    expect(requests).toHaveLength(0);
  });

  it('refuse deux mots de passe differents', () => {
    fillValidForm();
    component.form.controls.confirmPassword.setValue('UnAutreMdp123');
    const requests: RegistrationFormValue[] = [];
    component.registerRequested.subscribe((value) => requests.push(value));

    component.submit();

    expect(component.form.hasError('passwordMismatch')).toBe(true);
    expect(requests).toHaveLength(0);
  });

  it('refuse un mot de passe sans minuscule', () => {
    fillValidForm();
    component.form.controls.password.setValue('PASSWORD123');
    component.form.controls.confirmPassword.setValue('PASSWORD123');

    expect(component.form.controls.password.invalid).toBe(true);
  });

  it('emet le formulaire valide sans creer de compte', () => {
    fillValidForm();
    const requests: RegistrationFormValue[] = [];
    component.registerRequested.subscribe((value) => requests.push(value));

    component.submit();

    expect(requests).toEqual([
      {
        givenName: 'Marc',
        name: 'Lambert',
        email: 'marc@example.be',
        password: 'Validpass123',
        accountType: 'utilisateur',
        conditions: true,
      },
    ]);
    expect(component.isLocallyValid()).toBe(true);
  });

  it('emet le type professionnel lorsque selectionne', () => {
    fillValidForm();
    component.setAccountType('professionnel');
    component.form.controls.professionalRole.setValue('agent');
    const requests: RegistrationFormValue[] = [];
    component.registerRequested.subscribe((value) => requests.push(value));

    component.submit();

    expect(requests[0].accountType).toBe('agent');
  });

  it('masque la validation locale apres modification du formulaire', () => {
    fillValidForm();
    component.submit();
    expect(component.isLocallyValid()).toBe(true);

    component.form.controls.email.setValue('nouveau@example.be');

    expect(component.isLocallyValid()).toBe(false);
  });
});
 */

import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { describe, expect, it } from 'vitest';
import { LanguageService } from '../../../../core/i18n/language.service';

import { AuthApiService } from '../../data-access/auth-api.service';
import { RegisterComponent } from './register.component';

describe('RegisterComponent', () => {
  it('réserve le champ BCE au notaire et conserve le champ IPI de l’agent', () => {
    TestBed.configureTestingModule({
      imports: [RegisterComponent],
      providers: [
        provideRouter([]),
        provideTranslateService({ lang: 'fr' }),
        { provide: AuthApiService, useValue: {} },
        { provide: LanguageService, useValue: {} },
      ],
    });
    const fixture = TestBed.createComponent(RegisterComponent);
    const component = fixture.componentInstance;
    component.setAccountType('professionnel');
    component.form.controls.professionalRole.setValue('agent');
    fixture.detectChanges();

    const page: HTMLElement = fixture.nativeElement;
    expect(page.querySelector('#register-agent-approval')).not.toBeNull();
    expect(page.querySelector('#register-agent-enterprise, #register-bce')).toBeNull();

    component.form.controls.professionalRole.setValue('notaire');
    fixture.changeDetectorRef.markForCheck();
    fixture.detectChanges();
    expect(page.querySelector('#register-bce')).not.toBeNull();
  });
});

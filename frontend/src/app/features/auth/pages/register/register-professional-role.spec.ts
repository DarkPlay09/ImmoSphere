import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';

import { RegisterComponent } from './register.component';
import { AuthApiService } from '../../data-access/auth-api.service';
import { of, throwError } from 'rxjs';

describe('RegisterComponent - type professionnel', () => {
  let component: RegisterComponent;
  const postRegisterForm = vi.fn();

  beforeEach(async () => {
    postRegisterForm.mockReset();
    postRegisterForm.mockReturnValue(of(undefined));
    await TestBed.configureTestingModule({
      imports: [RegisterComponent],
      providers: [provideRouter([]), provideTranslateService({ lang: 'fr' }),
        { provide: AuthApiService, useValue: { postRegisterForm } }],
    }).compileComponents();

    vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    component = TestBed.createComponent(RegisterComponent).componentInstance;
  });

  function fillValidForm(): void {
    component.form.patchValue({
      givenName: 'Marc',
      name: 'Lambert',
      email: 'marc.lambert@example.be',
      password: 'Belgique2026!',
      confirmPassword: 'Belgique2026!',
      conditions: true,
    });
  }

  it('ne demande pas de profession pour un particulier', () => {
    fillValidForm();
    expect(component.form.controls.professionalRole.disabled).toBe(true);
    expect(component.form.valid).toBe(true);
  });

  it('exige une profession et les champs professionnels obligatoires si Professionnel / Agent est sélectionné', () => {
    fillValidForm();
    component.setAccountType('professionnel');

    expect(component.form.controls.professionalRole.enabled).toBe(true);
    expect(component.form.valid).toBe(false);

    component.form.controls.professionalRole.setValue('agent');
    expect(component.form.valid).toBe(false);

    component.form.patchValue({
      agentPhoneNumber: '+32 470 11 22 33',
      agentEnterpriseNumber: 'BE0403.170.701',
      agentApprovalNumber: 'IPI 501234',
    });
    expect(component.form.valid).toBe(true);
  });

  it('transmet les champs professionnels obligatoires pour un agent', () => {
    fillValidForm();
    component.setAccountType('professionnel');
    component.form.controls.professionalRole.setValue('agent');
    component.form.patchValue({
      agentPhoneNumber: '+32 470 11 22 33',
      agentEnterpriseNumber: 'BE0403.170.701',
      agentApprovalNumber: 'IPI 501234',
    });
    component.submit();
    expect(postRegisterForm).toHaveBeenCalledWith(
      expect.objectContaining({
        accountType: 'agent',
        phoneNumber: '+32 470 11 22 33',
        bceNumber: 'BE0403.170.701',
        approvalNumber: 'IPI 501234',
      }),
    );
  });

  it('exige un BCE pour un notaire et transmet le numéro', () => {
    fillValidForm();
    component.setAccountType('professionnel');
    component.form.controls.professionalRole.setValue('notaire');
    expect(component.form.controls.bceNumber.enabled).toBe(true);
    component.submit();
    expect(postRegisterForm).not.toHaveBeenCalled();
    component.form.controls.bceNumber.setValue('0403.170.701');
    component.submit();
    expect(postRegisterForm).toHaveBeenCalledWith(expect.objectContaining({ accountType: 'notaire', bceNumber: '0403.170.701' }));
  });

  it('affiche une erreur BCE et ne redirige pas après un refus', () => {
    fillValidForm();
    component.setAccountType('professionnel');
    component.form.controls.professionalRole.setValue('notaire');
    component.form.controls.bceNumber.setValue('0403.170.701');
    postRegisterForm.mockReturnValue(throwError(() => ({ error: { code: 'invalidBce' } })));
    component.submit();
    expect(component.errorKey()).toBe('auth.register.errors.invalidBce');
    expect(TestBed.inject(Router).navigate).not.toHaveBeenCalled();
  });

  it('efface le rôle professionnel lorsqu’on revient à Particulier', () => {
    component.setAccountType('professionnel');
    component.form.controls.professionalRole.setValue('notaire');
    component.setAccountType('particulier');

    expect(component.form.controls.professionalRole.value).toBeNull();
    expect(component.form.controls.professionalRole.disabled).toBe(true);
    expect(component.form.controls.bceNumber.disabled).toBe(true);
  });

  it('transmet utilisateur pour un particulier', () => {
    fillValidForm();
    component.submit();
    expect(postRegisterForm).toHaveBeenCalledWith(expect.objectContaining({ accountType: 'utilisateur' }));
    expect(postRegisterForm.mock.calls[0][0]).not.toHaveProperty('bceNumber');
  });
});

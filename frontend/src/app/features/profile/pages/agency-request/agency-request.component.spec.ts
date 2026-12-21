import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';
import { describe, expect, it, vi } from 'vitest';
import { AuthSessionService } from '../../../auth/data-access/auth-session.service';
import {
  AgencyRequestService,
  AgencyRequestStatus,
} from '../../data-access/agency-request.service';
import { AgencyRequestComponent } from './agency-request.component';

function setup(status: AgencyRequestStatus = {}) {
  const submit = vi.fn().mockReturnValue(of({ reference: 17, emailSent: false }));
  TestBed.configureTestingModule({
    imports: [AgencyRequestComponent],
    providers: [
      provideRouter([]),
      provideTranslateService({ lang: 'fr' }),
      {
        provide: AuthSessionService,
        useValue: {
          user: signal({
            email: 'agent@example.be',
            phoneNumber: '+32 471 12 34 56',
            enterpriseNumber: 'BE 0999.999.922',
          }),
        },
      },
      { provide: AgencyRequestService, useValue: { getStatus: () => of(status), submit } },
    ],
  });
  const fixture = TestBed.createComponent(AgencyRequestComponent);
  fixture.detectChanges();
  const component = fixture.componentInstance;
  component.form.patchValue({
    name: 'Agence',
    street: 'Rue du Parc',
    number: '2',
    city: 'Liège',
    postalCode: '4000',
    accepted: true,
  });
  const file = new File(['%PDF-1.7\n%%EOF'], 'preuve.pdf');
  return { fixture, component, submit, file };
}

describe('AgencyRequestComponent', () => {
  it.each([{ agency: 'Agence' }, { reference: 12 }])('hides the form when blocked', (status) => {
    const { fixture } = setup(status);
    expect(fixture.nativeElement.querySelector('form')).toBeNull();
  });

  it('requires proof, consent and a valid BCE', () => {
    const { component, submit, file } = setup();
    component.submit();
    component.files.set([file]);
    component.form.patchValue({ accepted: false });
    component.submit();
    component.form.patchValue({ accepted: true, bce: '0999999923' });
    component.submit();
    expect(submit).not.toHaveBeenCalled();
  });

  it('keeps the previous file after an invalid replacement and allows removal', () => {
    const { component, file } = setup();
    component.files.set([file]);
    component.select({ files: [new File(['test'], 'bad.exe')] } as unknown as HTMLInputElement, 0);
    expect(component.files()).toEqual([file]);
    expect(component.fileError()).toBe(true);
    component.remove(0);
    expect(component.files()).toHaveLength(0);
  });

  it('preserves the form on failure and shows the reference even if mail fails', () => {
    const { fixture, component, submit, file } = setup();
    component.files.set([file]);
    submit.mockReturnValueOnce(throwError(() => ({ status: 500 })));
    component.submit();
    expect(component.files()).toEqual([file]);
    expect(component.error()).toBe('failed');
    component.submit();
    fixture.detectChanges();
    expect(submit.mock.calls[1][0].get('email')).toBe('agent@example.be');
    expect(fixture.nativeElement.textContent).toContain('#17');
    expect(fixture.nativeElement.textContent).toContain('agencyRequest.mailFailed');
  });
});

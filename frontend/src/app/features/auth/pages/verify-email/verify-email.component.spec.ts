import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { AuthSessionService } from '../../data-access/auth-session.service';
import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { beforeEach, describe, expect, it, vi } from 'vitest';

import { AuthShellComponent } from '../../components/auth-shell/auth-shell.component';
import { VerifyEmailComponent } from './verify-email.component';

@Component({ selector: 'app-auth-shell', standalone: true, template: '<ng-content />' })
class AuthShellStubComponent {}

describe('VerifyEmailComponent', () => {
  let fixture: ComponentFixture<VerifyEmailComponent>;
  let component: VerifyEmailComponent;
  let http: HttpTestingController;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      imports: [VerifyEmailComponent],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: AuthSessionService, useValue: { refresh: vi.fn() } },
        provideTranslateService({ lang: 'fr', fallbackLang: 'fr' }),
      ],
    });

    TestBed.overrideComponent(VerifyEmailComponent, {
      remove: { imports: [AuthShellComponent] },
      add: { imports: [AuthShellStubComponent] },
    });

    await TestBed.compileComponents();
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(VerifyEmailComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('refuse un code incomplet sans déclencher de vérification', () => {
    component.email.set('user@example.org');
    component.onDigitInput({ target: { value: '1' } } as unknown as Event, 0);
    component.submit();

    expect(component.codeIncomplete()).toBe(true);
    http.verify();
  });

  it('accepte le collage d’un code entier et ne conserve que les chiffres', () => {
    const preventDefault = vi.fn();
    component.onDigitPaste({
      preventDefault,
      clipboardData: { getData: () => '12 34-56' },
    } as unknown as ClipboardEvent, 0);

    expect(preventDefault).toHaveBeenCalled();
    expect(component.code()).toBe('123456');
    expect(component.digits()).toEqual(['1', '2', '3', '4', '5', '6']);
  });

  it('envoie le code à six chiffres avec l’adresse du compte', () => {
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    component.email.set('user@example.org');
    component.onDigitInput({ target: { value: '123456' } } as unknown as Event, 0);
    component.submit();

    const request = http.expectOne((req) => req.url.endsWith('/api/auth/verify-email'));
    expect(request.request.body).toEqual({ email: 'user@example.org', code: '123456' });
    request.flush(null);
    expect(navigate).toHaveBeenCalledWith(['/properties']);
    http.verify();
  });

  it('respecte l’autorisation et le délai de renvoi du code', () => {
    component.email.set('user@example.org');
    fixture.componentRef.setInput('canResend', false);
    fixture.detectChanges();
    component.resend();
    http.verify();

    fixture.componentRef.setInput('canResend', true);
    fixture.detectChanges();
    component.resend();
    const request = http.expectOne((req) => req.url.endsWith('/api/auth/resend-confirmation'));
    expect(request.request.headers.get('Accept-Language')).toBe('fr');
    expect(request.request.body).toEqual({ email: 'user@example.org' });
    request.flush({ message: 'ok' });
    expect(component.resendFeedback()).toBe('success');
    component.resend();
    http.verify();
  });
});

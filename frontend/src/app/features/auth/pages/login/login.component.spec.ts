import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTranslateService, TranslateService } from '@ngx-translate/core';
import { describe, expect, it } from 'vitest';

import { AuthSessionService } from '../../data-access/auth-session.service';
import { PostLoginRedirectService } from '../../data-access/post-login-redirect.service';
import { LoginComponent } from './login.component';

describe('LoginComponent', () => {
  it('affiche le refus de connexion jusqu’à la modification des identifiants', () => {
    TestBed.configureTestingModule({
      imports: [LoginComponent],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideTranslateService(),
        { provide: AuthSessionService, useValue: {} },
        { provide: PostLoginRedirectService, useValue: {} },
      ],
    });
    const translate = TestBed.inject(TranslateService);
    const message = 'Adresse e-mail ou mot de passe incorrect.';
    translate.setTranslation('fr', { auth: { login: { errors: { invalidCredentials: message } } } });
    translate.use('fr');

    const fixture = TestBed.createComponent(LoginComponent);
    fixture.detectChanges();
    const form = fixture.componentInstance.form;
    form.patchValue({ email: 'test@example.be', password: 'incorrect' });
    const page: HTMLElement = fixture.nativeElement;
    page.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne(req => req.method === 'POST' && req.url.endsWith('/api/auth/login'))
      .flush({}, { status: 401, statusText: 'Unauthorized' });
    fixture.detectChanges();

    const alert = () => page.querySelector('[role="alert"]');
    expect(alert()?.textContent?.trim()).toBe(message);
    form.controls.rememberMe.setValue(true);
    fixture.detectChanges();
    expect(alert()?.textContent?.trim()).toBe(message);
    form.controls.password.setValue('corrigé');
    fixture.detectChanges();
    expect(alert()).toBeNull();
    http.verify();
  });
});

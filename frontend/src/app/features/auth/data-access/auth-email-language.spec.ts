import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideTranslateService, TranslateService } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';

import { AuthApiService } from './auth-api.service';

describe('Langue des e-mails de connexion', () => {
  it('transmet la langue active à chaque demande sans modifier le compte', async () => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideTranslateService({ lang: 'fr' }),
      ],
    });

    const api = TestBed.inject(AuthApiService);
    const http = TestBed.inject(HttpTestingController);
    const translate = TestBed.inject(TranslateService);
    const email = 'user@example.org';

    await firstValueFrom(translate.use('nl'));
    const resend = firstValueFrom(api.resendConfirmation(email));
    const confirmation = http.expectOne((request) => request.url.endsWith('/api/auth/resend-confirmation'));
    expect(confirmation.request.headers.get('Accept-Language')).toBe('nl');
    confirmation.flush({ message: 'ok' });
    await resend;

    await firstValueFrom(translate.use('de'));
    const reset = firstValueFrom(api.postForgotPassword(email));
    const password = http.expectOne((request) => request.url.endsWith('/api/auth/verify-email-pswd'));
    expect(password.request.headers.get('Accept-Language')).toBe('de');
    password.flush({ message: 'ok' });
    await reset;
    http.verify();
  });
});

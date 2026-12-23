import { HttpClient, provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { TranslateService, provideTranslateService } from '@ngx-translate/core';
import { Subject, firstValueFrom, of, throwError } from 'rxjs';

import { AuthSessionService, type AuthenticatedUser } from '../../features/auth/data-access/auth-session.service';
import { LanguageService } from './language.service';
import { initialLanguage } from './languages.data';

describe('LanguageService', () => {
  let service: LanguageService;
  let user: AuthenticatedUser | null;
  const patch = vi.fn();

  beforeEach(() => {
    user = null;
    patch.mockReset().mockReturnValue(of(null));
    TestBed.configureTestingModule({
      providers: [
        provideTranslateService({ lang: 'fr' }),
        { provide: HttpClient, useValue: { patch } },
        {
          provide: AuthSessionService,
          useValue: {
            user: () => user,
            status: () => (user ? 'authenticated' : 'anonymous'),
            updateCurrentUser: (value: AuthenticatedUser) => (user = value),
          },
        },
      ],
    });
    service = TestBed.inject(LanguageService);
  });

  afterEach(() => localStorage.removeItem('preferredLanguage'));


  it('ignore la réponse du serveur si le compte a changé', async () => {
    const response = new Subject<void>();
    patch.mockReturnValueOnce(response);
    user = { id: '1', email: 'a@example.org', language: 'fr' };
    const change = firstValueFrom(service.change('de'), { defaultValue: undefined });
    user = { id: '2', email: 'b@example.org', language: 'fr' };
    response.next();
    response.complete();
    await change;
    expect(user.language).toBe('fr');
    expect(TestBed.inject(TranslateService).currentLang()).toBe('fr');
    expect(localStorage.getItem('preferredLanguage')).toBeNull();
  });

  it('restaure la langue du visiteur sans appeler l’API', async () => {
    await firstValueFrom(service.change('nl'));
    expect(initialLanguage()).toBe('nl');
    expect(TestBed.inject(TranslateService).currentLang()).toBe('nl');
    expect(patch).not.toHaveBeenCalled();
  });

  it('enregistre les choix successifs du compte sans doublon', async () => {
    user = { id: '1', email: 'test@example.org', language: 'fr' };
    await Promise.all([
      firstValueFrom(service.change('de')),
      firstValueFrom(service.change('en')),
      firstValueFrom(service.change('en')),
    ]);
    expect(patch.mock.calls.map((call) => call[2].params.lang)).toEqual(['de', 'en']);
    expect(user.language).toBe('en');
    expect(initialLanguage()).toBe('en');
  });

  it('conserve le choix précédent en cas d’échec et permet de réessayer', async () => {
    user = { id: '1', email: 'test@example.org', language: 'fr' };
    patch.mockReturnValueOnce(throwError(() => new Error('API')));
    await expect(firstValueFrom(service.change('nl'))).rejects.toThrow('API');
    expect(user.language).toBe('fr');
    expect(TestBed.inject(TranslateService).currentLang()).toBe('fr');
    await firstValueFrom(service.change('nl'));
    expect(user.language).toBe('nl');
  });
});

describe('Préférence du compte', () => {
  afterEach(() => localStorage.removeItem('preferredLanguage'));


  it('attend la session avant de sauvegarder le choix sur le compte', async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideTranslateService({ lang: 'fr' })],
    });
    const http = TestBed.inject(HttpTestingController);
    const service = TestBed.inject(LanguageService);
    const change = firstValueFrom(service.change('nl'));
    http.expectNone((request) => request.method === 'PATCH');

    http.expectOne((request) => request.url.endsWith('/api/auth/me')).flush({
      id: '42', email: 'user@example.org', language: 'de',
    });
    TestBed.tick();
    const patch = http.expectOne((request) => request.method === 'PATCH');
    expect(patch.request.params.get('lang')).toBe('nl');
    patch.flush(null);
    await change;
    expect(initialLanguage()).toBe('nl');
    http.verify();
  });

  it('restaure la langue du compte et envoie uniquement le nouveau code en paramètre', async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideTranslateService({ lang: 'fr' })],
    });
    const http = TestBed.inject(HttpTestingController);
    const session = TestBed.inject(AuthSessionService);
    http.expectOne((request) => request.url.endsWith('/api/auth/me')).flush({
      id: '42', email: 'user@example.org', language: 'de',
    });
    expect(initialLanguage()).toBe('de');
    const change = firstValueFrom(TestBed.inject(LanguageService).change('en'));
    await Promise.resolve();
    const patch = http.expectOne((request) => request.url.endsWith('/api/language'));
    expect(patch.request.method).toBe('PATCH');
    expect(patch.request.params.toString()).toBe('lang=en');
    expect(patch.request.body).toBeNull();
    patch.flush(null, { status: 204, statusText: 'No Content' });
    await change;
    expect(session.user()?.language).toBe('en');
    expect(initialLanguage()).toBe('en');
    http.verify();
  });
});

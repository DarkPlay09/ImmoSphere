import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';

import { provideRouter } from '@angular/router';
import { provideHttpClient, withInterceptors } from '@angular/common/http';

import { provideTranslateService } from '@ngx-translate/core';
import { provideTranslateHttpLoader } from '@ngx-translate/http-loader';

import { initialLanguage } from './core/i18n/languages.data';
import { routes } from './app.routes';

import { authCsrfInterceptor } from './features/auth/data-access/auth-csrf.interceptor';
import { authTokenInterceptor } from './features/auth/data-access/auth-token.interceptor';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),

    provideRouter(routes),

    provideHttpClient(withInterceptors([authCsrfInterceptor, authTokenInterceptor])),

    provideTranslateService({
      lang: initialLanguage(),
      fallbackLang: 'fr',
      loader: provideTranslateHttpLoader({
        prefix: '/i18n/',
        suffix: '.json',
      }),
    }),
  ],
};

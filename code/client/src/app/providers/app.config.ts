import { DATE_PIPE_DEFAULT_OPTIONS, registerLocaleData } from '@angular/common';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import localeEs from '@angular/common/locales/es';
import {
  ApplicationConfig,
  inject,
  LOCALE_ID,
  provideAppInitializer,
  provideZoneChangeDetection,
} from '@angular/core';
import { provideRouter, withInMemoryScrolling } from '@angular/router';
import { httpCacheInterceptor } from '@app/providers/http-interceptors/http-cache.interceptor';
import { jwtInterceptor } from '@app/providers/http-interceptors/jwt.interceptor';
import { resultResponseInterceptor } from '@app/providers/http-interceptors/result-response.interceptor';
import { routes } from '@app/routing/app.routes';
import { ConfiguracionService } from '@entities/configuracion';
import { REGION } from '@shared/config';

registerLocaleData(localeEs);

export const appConfig: ApplicationConfig = {
  providers: [
    provideZoneChangeDetection({
      eventCoalescing: true,
      runCoalescing: true,
    }),
    provideRouter(
      routes,
      withInMemoryScrolling({
        anchorScrolling: 'enabled',
        scrollPositionRestoration: 'enabled',
      }),
    ),
    provideHttpClient(
      withInterceptors([
        jwtInterceptor,
        resultResponseInterceptor,
        httpCacheInterceptor,
      ]),
    ),
    provideAppInitializer(() =>
      inject(ConfiguracionService).loadConfiguracion(),
    ),
    { provide: LOCALE_ID, useValue: REGION.angularLocale },
    {
      provide: DATE_PIPE_DEFAULT_OPTIONS,
      useValue: { timezone: REGION.utcOffset },
    },
  ],
};

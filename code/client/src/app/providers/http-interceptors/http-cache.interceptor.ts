import { HttpInterceptorFn, HttpResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { CacheHttpStore, CONSULTA_SIN_CAMBIOS } from '@shared/api';
import { of } from 'rxjs';
import { finalize, tap } from 'rxjs/operators';

const SIN_CACHE = /\b(no-store|no-cache)\b/i;

export const httpCacheInterceptor: HttpInterceptorFn = (request, next) => {
  const cache = inject(CacheHttpStore);

  if (request.method !== 'GET') {
    if (request.context.get(CONSULTA_SIN_CAMBIOS)) return next(request);

    cache.invalidar();

    return next(request).pipe(finalize(() => cache.invalidar()));
  }

  const key = request.urlWithParams;
  const hit = cache.obtener(key);

  if (hit) return of(hit);

  const version = cache.version;

  return next(request).pipe(
    tap((event) => {
      if (!(event instanceof HttpResponse)) return;

      if (SIN_CACHE.test(event.headers.get('Cache-Control') ?? '')) {
        cache.eliminar(key);
        return;
      }

      cache.guardar(key, event, version);
    }),
  );
};

import {
  HttpErrorResponse,
  HttpEvent,
  HttpHandlerFn,
  HttpInterceptorFn,
  HttpRequest,
} from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '@entities/user';
import { Observable, throwError } from 'rxjs';
import { catchError, finalize, shareReplay, switchMap } from 'rxjs/operators';

const SESSION_ENDPOINTS = [
  '/api/auth/login',
  '/api/auth/refresh',
  '/api/auth/logout',
  '/api/auth/externo/intercambiar',
];

@Injectable({ providedIn: 'root' })
export class SessionRefresh {
  private readonly authService = inject(AuthService);
  private pending$: Observable<void> | null = null;

  renew(): Observable<void> {
    this.pending$ ??= this.authService.refreshSession().pipe(
      finalize(() => (this.pending$ = null)),
      shareReplay({ bufferSize: 1, refCount: true }),
    );
    return this.pending$;
  }
}

export const jwtInterceptor: HttpInterceptorFn = (outgoingRequest, next) => {
  const authService = inject(AuthService);
  const sessionRefresh = inject(SessionRefresh);
  const router = inject(Router);
  const request = outgoingRequest.clone({ withCredentials: true });

  if (SESSION_ENDPOINTS.some((endpoint) => request.url.includes(endpoint)))
    return next(request);

  return next(request).pipe(
    catchError((error) =>
      error instanceof HttpErrorResponse &&
      error.status === 401 &&
      authService.isLoggedIn()
        ? retryWithRenewedSession(request, next, sessionRefresh, () => {
            authService.clear();
            router.navigate(['/login']);
          })
        : throwError(() => error),
    ),
  );
};

function retryWithRenewedSession(
  request: HttpRequest<unknown>,
  next: HttpHandlerFn,
  sessionRefresh: SessionRefresh,
  endSession: () => void,
): Observable<HttpEvent<unknown>> {
  return sessionRefresh.renew().pipe(
    switchMap(() => next(request)),
    catchError((refreshError) => {
      endSession();
      return throwError(() => refreshError);
    }),
  );
}

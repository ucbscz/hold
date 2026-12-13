import {
  HttpErrorResponse,
  HttpEvent,
  HttpInterceptorFn,
  HttpResponse,
} from '@angular/common/http';
import { throwError } from 'rxjs';
import { catchError, map } from 'rxjs/operators';
import { ResultResponse } from './result-response';

export const resultResponseInterceptor: HttpInterceptorFn = (request, next) =>
  next(request).pipe(
    map((event) =>
      event instanceof HttpResponse && isResultResponse(event.body)
        ? unwrap(event, event.body)
        : event,
    ),
    catchError((error: HttpErrorResponse) => {
      const body: unknown = error.error;

      if (!isResultResponse(body)) return throwError(() => error);

      return throwError(() => ({
        status: error.status,
        error: {
          message:
            body.errors?.[0] || body.successMessage || 'Error en la solicitud',
          errors: body.validationErrors || [],
          statusCode: error.status,
        },
      }));
    }),
  );

function unwrap(
  event: HttpResponse<unknown>,
  body: ResultResponse<unknown>,
): HttpEvent<unknown> {
  switch (body.status) {
    case 200:
    case 201:
      return event.clone({ body: body.value });
    case 400:
      return event.clone({
        body: {
          message:
            body.validationErrors
              ?.map((e) => `${e.propertyName}: ${e.description}`)
              .join(', ') || 'Errores de validación',
          errors: body.validationErrors || [],
          statusCode: 400,
        },
      });
    case 404:
      return event.clone({
        body: {
          message: body.errors?.[0] || 'Recurso no encontrado',
          statusCode: 404,
        },
      });
    case 409:
      return event.clone({
        body: {
          message: body.errors?.[0] || 'Conflicto en la solicitud',
          statusCode: 409,
        },
      });
    default:
      return event;
  }
}

function isResultResponse(body: unknown): body is ResultResponse<unknown> {
  return Boolean(
    body &&
    typeof body === 'object' &&
    'status' in body &&
    'value' in body &&
    'errors' in body,
  );
}

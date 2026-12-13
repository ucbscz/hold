import { HttpErrorResponse } from '@angular/common/http';
import { extractErrorMessage } from './error-handler';

describe('extractErrorMessage', () => {
  const traceId = '4bf92f3577b34da6a3ce929d0e0e4736';

  function problem(status: number, detail: string): HttpErrorResponse {
    return new HttpErrorResponse({
      status,
      error: { status, title: 'Error', detail, traceId },
    });
  }

  it('shows the server error code so the failure can be found in the logs', () => {
    expect(
      extractErrorMessage(problem(500, 'Error interno del servidor.')),
    ).toBe(`Error interno del servidor. Código de error: ${traceId}`);
  });

  it('shows only the detail for client errors', () => {
    expect(extractErrorMessage(problem(409, 'Registro duplicado'))).toBe(
      'Registro duplicado',
    );
  });

  it('keeps reading the API error list', () => {
    const error = new HttpErrorResponse({
      status: 400,
      error: { Errors: ['Carnet ya existe'] },
    });

    expect(extractErrorMessage(error)).toBe('Carnet ya existe');
  });
});

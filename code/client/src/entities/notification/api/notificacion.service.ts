import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from '@shared/config';
import { ApiResponse, extractApiValue } from '@shared/api';
import { map, Observable } from 'rxjs';
import { Notificacion } from '../model/notificacion.model';

@Injectable({
  providedIn: 'root',
})
export class NotificacionApiService {
  private readonly http = inject(HttpClient);

  private readonly url = environment.apiUrl + '/api/notificaciones';

  obtenerNotificaciones(): Observable<Notificacion[]> {
    return this.http
      .get<ApiResponse<Notificacion[]>>(this.url)
      .pipe(map((data) => extractApiValue(data, [])));
  }

  marcarLeida(id: number): Observable<unknown> {
    return this.http.patch<unknown>(`${this.url}/${id}/lectura`, {});
  }

  marcarTodasLeidas(): Observable<unknown> {
    return this.http.patch<unknown>(`${this.url}/lectura`, {});
  }
}

import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from '@shared/config';
import { Observable } from 'rxjs';

@Injectable({
  providedIn: 'root',
})
export class AvisoDisponibilidadService {
  private readonly http = inject(HttpClient);

  private readonly url = environment.apiUrl + '/api/avisos';

  registrar(idGrupoEquipo: number, fecha: Date): Observable<unknown> {
    return this.http.post<unknown>(this.url, {
      IdGrupoEquipo: idGrupoEquipo,
      Fecha: fecha.toISOString(),
      Cantidad: 1,
    });
  }
}

import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Carrera } from '../model/carrera';
import { environment } from '@shared/config';
import { ApiResponse, extractApiValue } from '@shared/api';
import { map, Observable } from 'rxjs';
import { CarreraApiItem } from './carrera-api-item';
@Injectable({
  providedIn: 'root',
})
export class CarreraService {
  private readonly http = inject(HttpClient);

  private readonly apiUrl = environment.apiUrl + '/api/carreras';

  obtenerCarreras(): Observable<Carrera[]> {
    return this.http.get<ApiResponse<CarreraApiItem[]>>(this.apiUrl).pipe(
      map((response) =>
        extractApiValue(response, []).map((item) => ({
          Id: item.Id,
          Nombre: item.Nombre,
          Codigo: item.Codigo ?? null,
        })),
      ),
    );
  }

  crearCarrera(carrera: Carrera) {
    const envio = {
      Nombre: carrera.Nombre,
      Codigo: carrera.Codigo,
    };
    return this.http.post<unknown>(this.apiUrl, envio);
  }

  actualizarCarrera(carrera: Carrera) {
    const envio = {
      Id: carrera.Id,
      Nombre: carrera.Nombre,
      Codigo: carrera.Codigo,
    };
    return this.http.put<unknown>(`${this.apiUrl}/${carrera.Id}`, envio);
  }

  eliminarCarrera(id: number) {
    return this.http.delete<unknown>(this.apiUrl + '/' + id);
  }
}

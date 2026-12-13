import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Muebles } from '../model/mueble';
import { environment } from '@shared/config';
import { ApiResponse, extractApiValue } from '@shared/api';
import { map, Observable } from 'rxjs';
import { MuebleApiItem } from './mueble-api-item';
@Injectable({
  providedIn: 'root',
})
export class MuebleService {
  private readonly http = inject(HttpClient);

  private readonly apiUrl = environment.apiUrl + '/api/muebles';

  crearMueble(mueble: Muebles) {
    return this.http.post<unknown>(this.apiUrl, this.cuerpo(mueble));
  }

  obtenerMuebles(): Observable<Muebles[]> {
    return this.http.get<ApiResponse<MuebleApiItem[]>>(this.apiUrl).pipe(
      map((data) =>
        extractApiValue(data, []).map((item) => ({
          Id: item.Id,
          Nombre: item.Nombre,
          NumeroGaveteros: item.NumeroGaveteros,
          Ubicacion: item.Ubicacion,
          IdAmbiente: item.IdAmbiente ?? null,
          NombreAmbiente: item.NombreAmbiente ?? null,
          Tipo: item.Tipo,
          Costo: item.Costo,
          Longitud: item.Longitud,
          Profundidad: item.Profundidad,
          Altura: item.Altura,
        })),
      ),
    );
  }

  actualizarMueble(mueble: Muebles) {
    return this.http.put<unknown>(`${this.apiUrl}/${mueble.Id}`, {
      Id: mueble.Id,
      ...this.cuerpo(mueble),
    });
  }

  eliminarMueble(id: number) {
    return this.http.delete<unknown>(`${this.apiUrl}/${id}`);
  }

  private cuerpo(mueble: Muebles) {
    return {
      Nombre: mueble.Nombre,
      Tipo: mueble.Tipo,
      Costo: mueble.Costo,
      Ubicacion: mueble.Ubicacion,
      IdAmbiente: mueble.IdAmbiente,
      Longitud: mueble.Longitud,
      Profundidad: mueble.Profundidad,
      Altura: mueble.Altura,
    };
  }
}

import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Componente } from '../model/componente';
import { environment } from '@shared/config';
import { ApiResponse, extractApiValue } from '@shared/api';
import { map, Observable } from 'rxjs';
import { ComponenteApiItem } from './componente-api-item';
@Injectable({
  providedIn: 'root',
})
export class ComponenteService {
  private readonly http = inject(HttpClient);

  private readonly apiUrl = environment.apiUrl + '/api/componentes';

  crearComponente(componente: Componente) {
    return this.http.post<unknown>(this.apiUrl, this.cuerpo(componente));
  }

  obtenerComponentes(): Observable<Componente[]> {
    return this.http.get<ApiResponse<ComponenteApiItem[]>>(this.apiUrl).pipe(
      map((data) =>
        extractApiValue(data, []).map((item) => ({
          Id: item.Id,
          Nombre: item.Nombre,
          Modelo: item.Modelo,
          Tipo: item.Tipo,
          Descripcion: item.Descripcion,
          PrecioReferencia: item.PrecioReferencia,
          NombreEquipo: item.NombreEquipo,
          CodigoImtEquipo: item.CodigoImtEquipo,
          UrlDataSheet: item.UrlDataSheet,
          IdEquipo: item.IdEquipo,
        })),
      ),
    );
  }

  actualizarComponente(componente: Componente) {
    return this.http.put<unknown>(`${this.apiUrl}/${componente.Id}`, {
      Id: componente.Id,
      ...this.cuerpo(componente),
    });
  }

  eliminarComponente(id: number) {
    return this.http.delete<unknown>(this.apiUrl + '/' + id);
  }

  private cuerpo(componente: Componente) {
    return {
      Nombre: componente.Nombre,
      Modelo: componente.Modelo,
      Tipo: componente.Tipo,
      Descripcion: componente.Descripcion,
      PrecioReferencia: componente.PrecioReferencia,
      UrlDataSheet: componente.UrlDataSheet,
      IdEquipo: componente.IdEquipo || 0,
    };
  }
}

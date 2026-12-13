import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Categorias } from '../model/categoria';
import { environment } from '@shared/config';
import { ApiResponse, extractApiValue } from '@shared/api';
import { map, Observable } from 'rxjs';
import { CategoriaApiItem } from './categoria-api-item';
@Injectable({
  providedIn: 'root',
})
export class CategoriaService {
  private readonly http = inject(HttpClient);

  private readonly apiurl = environment.apiUrl + '/api/categorias';

  obtenercategorias(): Observable<Categorias[]> {
    return this.http.get<ApiResponse<CategoriaApiItem[]>>(this.apiurl).pipe(
      map((data) =>
        extractApiValue(data, []).map((item) => ({
          Id: item.Id,
          Nombre: item.Nombre,
        })),
      ),
    );
  }

  crearCategoria(categoria: Categorias) {
    const envio = {
      Nombre: categoria.Nombre,
    };
    return this.http.post<unknown>(this.apiurl, envio);
  }

  actualizarCategoria(categoria: Categorias) {
    const envio = {
      Id: categoria.Id,
      Nombre: categoria.Nombre,
    };
    return this.http.put<unknown>(`${this.apiurl}/${categoria.Id}`, envio);
  }

  eliminarCategoria(id: number) {
    return this.http.delete<unknown>(this.apiurl + '/' + id);
  }
}

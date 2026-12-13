import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { EmpresaMantenimiento } from '../model/empresa-mantenimiento';
import { environment } from '@shared/config';
import { ApiResponse, extractApiValue } from '@shared/api';
import { map, Observable } from 'rxjs';
import { EmpresaMantenimientoApiItem } from './empresa-mantenimiento-api-item';
@Injectable({
  providedIn: 'root',
})
export class EmpresamantenimientoService {
  private readonly http = inject(HttpClient);

  private readonly apiUrl = environment.apiUrl + '/api/empresas';

  crearEmpresaMantenimiento(empresa: EmpresaMantenimiento) {
    return this.http.post<unknown>(this.apiUrl, this.cuerpo(empresa));
  }

  obtenerEmpresaMantenimiento(): Observable<EmpresaMantenimiento[]> {
    return this.http
      .get<ApiResponse<EmpresaMantenimientoApiItem[]>>(this.apiUrl)
      .pipe(
        map((data) =>
          extractApiValue(data, []).map((item) => ({
            Id: item.Id,
            NombreEmpresa: item.NombreEmpresa,
            NombreResponsable: item.NombreResponsable,
            ApellidoResponsable: item.ApellidoResponsable,
            Telefono: item.Telefono,
            Nit: item.Nit,
            Direccion: item.Direccion,
          })),
        ),
      );
  }

  actualizarEmpresaMantenimiento(empresa: EmpresaMantenimiento) {
    return this.http.put<unknown>(`${this.apiUrl}/${empresa.Id}`, {
      Id: empresa.Id,
      ...this.cuerpo(empresa),
    });
  }

  eliminarEmpresaMantenimiento(id: number) {
    return this.http.delete<unknown>(`${this.apiUrl}/${id}`);
  }

  private cuerpo(empresa: EmpresaMantenimiento) {
    return {
      NombreEmpresa: empresa.NombreEmpresa,
      NombreResponsable: empresa.NombreResponsable,
      ApellidoResponsable: empresa.ApellidoResponsable,
      Telefono: empresa.Telefono,
      Nit: empresa.Nit,
      Direccion: empresa.Direccion,
    };
  }
}

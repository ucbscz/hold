import { INVENTORY_LABELS } from '@shared/config';
import { CommonModule } from '@angular/common';
import { Component, inject } from '@angular/core';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import { Accesorio, AccesoriosService } from '@entities/accessory';
import {
  Aviso,
  AvisoEliminarComponent,
  BuscadorComponent,
  MostrarerrorComponent,
} from '@shared/ui';
import {
  AdminTabsComponent,
  ColumnaOrdenableComponent,
  TablaGestion,
} from '@shared/lib/admin-table';
import { StickyScrollDirective } from '@shared/lib/directives';
import { extractErrorMessage } from '@shared/lib/error';
import { AuditPanelComponent } from '@entities/audit-log';
import { AccesoriosFormularioComponent } from '../accesorios-formulario/accesorios-formulario.component';
import { MoneyPipe } from '@shared/lib/money';
@Component({
  selector: 'app-accesorios-tabla',
  imports: [
    MoneyPipe,
    ColumnaOrdenableComponent,
    AdminTabsComponent,
    StickyScrollDirective,
    CommonModule,
    FormsModule,
    ReactiveFormsModule,
    AccesoriosFormularioComponent,
    AvisoEliminarComponent,
    MostrarerrorComponent,
    Aviso,
    BuscadorComponent,
    AuditPanelComponent,
  ],
  templateUrl: './accesorios-tabla.component.html',
  styleUrls: [
    '../../../../shared/lib/admin-table/tabla-admin.css',
    './accesorios-tabla.component.css',
  ],
})
export class AccesoriosTablaComponent extends TablaGestion {
  private readonly accesoriosapi = inject(AccesoriosService);

  protected readonly etiquetas = INVENTORY_LABELS;
  accesorios: Accesorio[] = [];
  accesorioscopia: Accesorio[] = [];
  accesorioSeleccionado: Accesorio = new Accesorio();
  override columnas: string[] = [
    'Nombre',
    'Modelo',
    'Tipo',
    INVENTORY_LABELS.equipmentInternalCode,
    'Precio',
  ];

  ngOnInit() {
    this.cargarAccesorios();
  }

  limpiarAccesorioSeleccionado() {
    this.accesorioSeleccionado = new Accesorio();
  }

  crearaccesorio() {
    this.botoneditar.set(false);
    this.botoncrear.set(true);
  }

  actualizarDatos(): void {
    this.botoncrear.set(false);
    this.botoneditar.set(false);
    this.cargarAccesorios();
    this.auditRefresh++;
  }

  cargarAccesorios() {
    this.accesoriosapi.obtenerAccesorios().subscribe({
      next: (data: Accesorio[]) => {
        this.accesorios = data;
        this.accesorioscopia = [...this.accesorios];
        this.aplicarFiltros();
        this.aplicarOrdenActualSiExiste();
      },
      error: (error) => {
        const errorMsg = extractErrorMessage(
          error,
          'Error al cargar los accesorios. Por favor, intente más tarde.',
        );
        this.mensajeerror = errorMsg;
        this.error.set(true);
      },
    });
  }

  aplicarFiltros(event?: [string, string]) {
    const busqueda = this.mantenerBusqueda(event);
    if (busqueda[0].trim() !== '') {
      const busquedaNormalizada = this.normalizeText(busqueda[0]);
      this.accesorios = this.accesorioscopia.filter((accesorio) => {
        switch (busqueda[1]) {
          case 'Nombre':
            return this.normalizeText(accesorio.nombre || '').includes(
              busquedaNormalizada,
            );
          case 'Modelo':
            return this.normalizeText(accesorio.modelo || '').includes(
              busquedaNormalizada,
            );
          case 'Tipo':
            return this.normalizeText(accesorio.tipo || '').includes(
              busquedaNormalizada,
            );
          case INVENTORY_LABELS.equipmentInternalCode:
            return this.normalizeText(
              String(accesorio.codigo_imt || ''),
            ).includes(busquedaNormalizada);
          case 'Precio':
            return this.normalizeText(String(accesorio.precio || '')).includes(
              busquedaNormalizada,
            );
          default:
            return (
              this.normalizeText(accesorio.nombre || '').includes(
                busquedaNormalizada,
              ) ||
              this.normalizeText(accesorio.modelo || '').includes(
                busquedaNormalizada,
              ) ||
              this.normalizeText(accesorio.tipo || '').includes(
                busquedaNormalizada,
              ) ||
              this.normalizeText(String(accesorio.codigo_imt || '')).includes(
                busquedaNormalizada,
              ) ||
              this.normalizeText(accesorio.nombreEquipoAsociado || '').includes(
                busquedaNormalizada,
              ) ||
              this.normalizeText(String(accesorio.precio || '')).includes(
                busquedaNormalizada,
              )
            );
        }
      });
    } else {
      this.accesorios = [...this.accesorioscopia];
    }
    this.aplicarOrdenActualSiExiste();
  }

  limpiarBusqueda() {
    this.limpiarBusquedaPersistida();
    this.accesorios = [...this.accesorioscopia];
    this.aplicarOrdenActualSiExiste();
  }

  editarAccesorio(accesorio: Accesorio) {
    this.botoncrear.set(false);
    this.accesorioSeleccionado = { ...accesorio };
    this.botoneditar.set(true);
  }

  eliminarAccesorio(accesorio: Accesorio) {
    this.accesorioSeleccionado = accesorio;
    this.alertaeliminar = true;
  }

  confirmarEliminacion() {
    this.accesoriosapi
      .eliminarAccesorio(this.accesorioSeleccionado.Id)
      .subscribe({
        next: (_response) => {
          this.cargarAccesorios();
          this.toast.success('Accesorio eliminado exitosamente.');
          this.auditRefresh++;
        },
        error: (error) => {
          const errorMsg = extractErrorMessage(
            error,
            'Error al eliminar el accesorio. Por favor, intente más tarde.',
          );
          this.mensajeerror = errorMsg;
          this.error.set(true);
        },
      });
    this.limpiarAccesorioSeleccionado();
    this.alertaeliminar = false;
  }

  cancelarEliminacion() {
    this.alertaeliminar = false;
    this.limpiarAccesorioSeleccionado();
  }

  override sortTable(e: { col: string; dir: 'asc' | 'desc' }): void {
    this.accesorios = this.sortByColumn(this.accesorios, e, {
      Nombre: (accesorio) => accesorio.nombre,
      Modelo: (accesorio) => accesorio.modelo,
      Tipo: (accesorio) => accesorio.tipo,
      [INVENTORY_LABELS.equipmentInternalCode]: (accesorio) =>
        accesorio.codigo_imt,
      Precio: (accesorio) => accesorio.precio,
    });
  }
}

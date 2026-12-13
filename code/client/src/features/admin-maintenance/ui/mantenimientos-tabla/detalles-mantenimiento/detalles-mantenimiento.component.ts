import { INVENTORY_LABELS } from '@shared/config';

import {
  Component,
  EventEmitter,
  Input,
  Output,
  signal,
  WritableSignal,
  inject,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Mantenimientos, MantenimientoService } from '@entities/maintenance';
import { CustomSelectComponent, OpcionSelect } from '@shared/ui';
@Component({
  selector: 'app-detalles-mantenimiento',
  imports: [FormsModule, CustomSelectComponent],
  templateUrl: './detalles-mantenimiento.component.html',
  styleUrl: './detalles-mantenimiento.component.css',
})
export class DetallesMantenimientoComponent {
  private readonly mantenimientoApi = inject(MantenimientoService);

  protected readonly etiquetas = INVENTORY_LABELS;
  @Input() mantenimientos: Mantenimientos[] = [];
  @Input() mostrardetalles: WritableSignal<boolean> = signal(true);
  @Output() actualizado = new EventEmitter<void>();
  guardando = false;
  readonly tipoOpciones: OpcionSelect[] = [
    { value: 'preventivo', label: 'Preventivo' },
    { value: 'correctivo', label: 'Correctivo' },
  ];

  guardarCambios(): void {
    if (!this.mantenimientos.length || this.guardando) return;

    this.guardando = true;
    this.mantenimientoApi
      .actualizarMantenimiento(this.mantenimientos)
      .subscribe({
        next: () => {
          this.guardando = false;
          this.actualizado.emit();
          this.cerrarDetalles();
        },
        error: () => (this.guardando = false),
      });
  }
  cerrarDetalles() {
    this.mostrardetalles.set(false);
  }
}

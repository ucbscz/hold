import {
  Component,
  EventEmitter,
  Input,
  Output,
  ViewEncapsulation,
  inject,
} from '@angular/core';
import { SidebarService } from '@shared/lib/sidebar';

export interface AdminNavigationGroup {
  label: string;
  items: string[];
}

const ICONS: Record<string, string> = {
  Ambientes: 'fas fa-door-open',
  Procedencias: 'fas fa-truck',
  Prestamos: 'fas fa-handshake',
  Carreras: 'fas fa-graduation-cap',
  Usuarios: 'fas fa-users',
  Categorias: 'fas fa-tags',
  Accesorios: 'fas fa-plug',
  Componentes: 'fas fa-microchip',
  Equipos: 'fas fa-laptop',
  'Grupos de Equipos': 'fas fa-layer-group',
  Gaveteros: 'fas fa-box',
  Muebles: 'fas fa-chair',
  Mantenimientos: 'fas fa-wrench',
  'Empresas de Mantenimiento': 'fas fa-building',
  Configuraciones: 'fas fa-sliders',
};

@Component({
  selector: 'app-sidebar',
  templateUrl: './sidebar.component.html',
  styleUrl: './sidebar.component.css',
  encapsulation: ViewEncapsulation.None,
})
export class SidebarComponent {
  sidebarService = inject(SidebarService);

  @Input() groups: AdminNavigationGroup[] = [];
  @Output() item = new EventEmitter<string>();
  @Input() activeItem = '';

  getIcon(label: string): string {
    return ICONS[label] ?? 'fas fa-circle';
  }

  clickitem(item: string) {
    this.item.emit(item);
    this.sidebarService.closeOnCompactViewport();
  }
}

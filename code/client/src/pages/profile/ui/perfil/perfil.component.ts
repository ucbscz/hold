import {
  Component,
  OnInit,
  signal,
  WritableSignal,
  inject,
} from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { Usuario, UsuarioService, UsuarioServiceAPI } from '@entities/user';
import { EditarComponent } from '@features/profile-edit';
@Component({
  selector: 'app-perfil',
  imports: [ReactiveFormsModule, EditarComponent],
  templateUrl: './perfil.component.html',
  styleUrls: ['./perfil.component.css'],
})
export class PerfilComponent implements OnInit {
  private readonly usuarioS = inject(UsuarioService);
  private readonly usuarioApi = inject(UsuarioServiceAPI);

  editar: WritableSignal<boolean> = signal(false);
  usuario: Usuario = new Usuario();
  constructor() {
    this.usuario = this.usuarioS.obtenerUsuario();
  }
  ngOnInit(): void {
    this.usuarioApi.obtenerPerfil().subscribe({
      next: (usuario) => {
        this.usuario = usuario;
        this.usuarioS.actualizarUsuario(usuario);
      },
    });
  }
  toggleEdit() {
    this.editar.set(!this.editar());
  }
  onGuardado(actualizado: Usuario) {
    this.usuario = { ...actualizado };
  }

  imagenSrc(imagen: string | null | undefined): string | null {
    if (!imagen) return null;
    return imagen.startsWith('data:')
      ? imagen
      : `data:image/jpeg;base64,${imagen}`;
  }
}

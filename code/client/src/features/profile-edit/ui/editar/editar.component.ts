import {
  Component,
  EventEmitter,
  Input,
  Output,
  signal,
  WritableSignal,
  inject,
} from '@angular/core';
import { VALIDATED_FORMS } from '@shared/lib/forms';
import { Usuario, UsuarioService, UsuarioServiceAPI } from '@entities/user';
import { extractErrorMessage } from '@shared/lib/error';
import {
  identityBase64ToDataUrl,
  identityDataUrlToBase64,
  imageErrorMessage,
  readIdentityImage,
} from '@shared/lib/image';
import {
  FirmaComponent,
  MostrarerrorComponent,
  ToastService,
} from '@shared/ui';
import { finalize } from 'rxjs';

@Component({
  selector: 'app-editar',
  imports: [VALIDATED_FORMS, MostrarerrorComponent, FirmaComponent],
  templateUrl: './editar.component.html',
  styleUrl: './editar.component.css',
})
export class EditarComponent {
  private readonly usuarioApi = inject(UsuarioServiceAPI);
  private readonly usuarioStore = inject(UsuarioService);
  private readonly toast = inject(ToastService);

  @Input() botoneditar: WritableSignal<boolean> = signal(true);
  @Input() usuario: Usuario = new Usuario();
  @Output() guardado = new EventEmitter<Usuario>();
  localUsuario: Usuario = new Usuario();
  error: WritableSignal<boolean> = signal(false);
  mensajeerror: string = '';
  contrasena: string = '';
  cargando: boolean = false;
  procesandoCarnet = false;
  procesandoFoto = false;
  fotoPerfilPreview = '';
  carnetFrentePreview = '';
  carnetAtrasPreview = '';
  firmaPreview = '';
  clickfirma: WritableSignal<boolean> = signal(false);
  mostrarContrasena = false;
  ngOnInit() {
    this.localUsuario = { ...this.usuario };
    this.fotoPerfilPreview = identityBase64ToDataUrl(
      this.localUsuario.imagen_perfil,
    );
    this.carnetFrentePreview = identityBase64ToDataUrl(
      this.localUsuario.imagen_frente_carnet,
    );
    this.carnetAtrasPreview = identityBase64ToDataUrl(
      this.localUsuario.imagen_atras_carnet,
    );
    this.firmaPreview = identityBase64ToDataUrl(
      this.localUsuario.imagen_firma,
      'image/png',
    );
  }
  guardarFirma(signatureData: string): void {
    this.firmaPreview = signatureData;
    this.localUsuario.imagen_firma = identityDataUrlToBase64(signatureData);
  }
  confirmar() {
    if (this.cargando || this.procesandoCarnet || this.procesandoFoto) return;
    this.cargando = true;
    this.usuarioApi
      .actualizarPerfil(this.localUsuario, this.contrasena)
      .pipe(finalize(() => (this.cargando = false)))
      .subscribe({
        next: (usuarioActualizado) => {
          this.usuarioStore.actualizarUsuario(usuarioActualizado);
          this.guardado.emit(usuarioActualizado);
          this.toast.success('Perfil actualizado correctamente.');
          this.cerrar();
        },
        error: (error) => {
          const errorMsg = extractErrorMessage(
            error,
            'Error al actualizar el usuario, intente mas tarde',
          );
          this.mensajeerror = errorMsg;
          this.error.set(true);
        },
      });
  }

  async cargarCarnet(event: Event, cara: 'frente' | 'atras'): Promise<void> {
    this.procesandoCarnet = true;
    try {
      const dataUrl = await readIdentityImage(event);
      if (!dataUrl) return;
      const base64 = identityDataUrlToBase64(dataUrl);
      if (cara === 'frente') {
        this.carnetFrentePreview = dataUrl;
        this.localUsuario.imagen_frente_carnet = base64;
      } else {
        this.carnetAtrasPreview = dataUrl;
        this.localUsuario.imagen_atras_carnet = base64;
      }
    } catch (error) {
      this.mensajeerror = imageErrorMessage(error);
      this.error.set(true);
    } finally {
      this.procesandoCarnet = false;
    }
  }

  async cargarFotoPerfil(event: Event): Promise<void> {
    this.procesandoFoto = true;
    try {
      const dataUrl = await readIdentityImage(event);
      if (!dataUrl) return;
      this.fotoPerfilPreview = dataUrl;
      this.localUsuario.imagen_perfil = identityDataUrlToBase64(dataUrl);
    } catch (error) {
      this.mensajeerror = imageErrorMessage(error);
      this.error.set(true);
    } finally {
      this.procesandoFoto = false;
    }
  }
  cerrar() {
    this.botoneditar.set(false);
  }
}

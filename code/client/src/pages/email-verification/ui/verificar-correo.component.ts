import { Component, OnInit, inject } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { UsuarioServiceAPI } from '@entities/user';

@Component({
  selector: 'app-verificar-correo',
  imports: [RouterLink],
  templateUrl: './verificar-correo.component.html',
  styleUrl: './verificar-correo.component.css',
})
export class VerificarCorreoComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly users = inject(UsuarioServiceAPI);

  estado: 'cargando' | 'verificado' | 'error' = 'cargando';

  ngOnInit(): void {
    const token = this.route.snapshot.queryParamMap.get('token');
    if (!token) {
      this.estado = 'error';
      return;
    }
    this.users.verificarCorreo(token).subscribe({
      next: () => (this.estado = 'verificado'),
      error: () => (this.estado = 'error'),
    });
  }
}

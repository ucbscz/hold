import { Component, signal, WritableSignal, inject } from '@angular/core';
import {
  NavigationCancel,
  NavigationEnd,
  NavigationError,
  NavigationStart,
  Router,
  RouterOutlet,
} from '@angular/router';
import { LoanReturnNavigationService } from '@features/cart';
import {
  AvisoExitoComponent,
  MostrarerrorComponent,
  PantallaCargaComponent,
  ToastService,
} from '@shared/ui';
import { NavbarComponent } from '@widgets/navigation';

@Component({
  selector: 'app-root',
  templateUrl: './app.component.html',
  imports: [
    NavbarComponent,
    RouterOutlet,
    PantallaCargaComponent,
    AvisoExitoComponent,
    MostrarerrorComponent,
  ],
})
export class AppComponent {
  private readonly router = inject(Router);
  private readonly loanReturnNavigation = inject(LoanReturnNavigationService);
  readonly toast = inject(ToastService);

  cargando: WritableSignal<boolean> = signal(false);

  constructor() {
    this.router.events.subscribe((event) => {
      if (event instanceof NavigationStart) {
        this.cargando.set(true);
      } else if (
        event instanceof NavigationEnd ||
        event instanceof NavigationCancel ||
        event instanceof NavigationError
      ) {
        this.cargando.set(false);

        if (event instanceof NavigationEnd) {
          this.loanReturnNavigation.track(event.urlAfterRedirects);
        }
      }
    });
  }
}

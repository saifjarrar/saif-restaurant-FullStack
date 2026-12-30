import { HashLocationStrategy, LocationStrategy } from '@angular/common';
import { HttpBackend, provideHttpClient } from '@angular/common/http';
import { Component, inject, Injectable, ViewEncapsulation } from '@angular/core';
import { bootstrapApplication } from '@angular/platform-browser';
import { provideRouter, Router, RouterOutlet } from '@angular/router';
import { routes } from '../app.routes';
import { LanguageService } from '../i18n/language';
import { AuthService } from '../services/auth-service/auth-service';
import { DemoBackend } from './demo-backend';
import { DemoSession } from './demo-session';

@Injectable()
class PreviewLocation extends HashLocationStrategy {
  override prepareExternalUrl(path: string) {
    return location.pathname + location.search + super.prepareExternalUrl(path);
  }
}

@Component({
  selector: 'app-root',
  imports: [RouterOutlet],
  templateUrl: './demo.html',
  styleUrl: './demo.css',
  encapsulation: ViewEncapsulation.None,
})
export class Demo {
  readonly session = inject(DemoSession);
  readonly locale = inject(LanguageService);
  private readonly router = inject(Router);

  switchView(kitchen: boolean) {
    this.session.isAdmin.set(kitchen);
    void this.router.navigateByUrl(kitchen ? '/layout/dashboard' : '/layout/menu');
  }
}

export function startDemo() {
  const workspace = routes.find((route) => route.path === 'layout')!;
  return bootstrapApplication(Demo, {
    providers: [
      provideRouter([workspace, { path: '**', redirectTo: 'layout/dashboard' }]),
      { provide: LocationStrategy, useClass: PreviewLocation },
      DemoSession,
      { provide: AuthService, useExisting: DemoSession },
      provideHttpClient(),
      { provide: HttpBackend, useClass: DemoBackend },
    ],
  });
}

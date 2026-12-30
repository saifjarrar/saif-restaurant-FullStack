import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot } from '@angular/router';
import { routes } from '../app.routes';
import { AuthService } from '../services/auth-service/auth-service';
import { adminGuard } from './auth-guards-guard';

describe('Kitchen access', () => {
  it.each(['orders', 'dashboard'])('guards direct links to %s', (path) => {
    const children = routes.find((route) => route.path === 'layout')!.children!;
    expect(children.find((route) => route.path === path)?.canActivate).toContain(adminGuard);
  });

  it.each([
    { loggedIn: false, admin: false, redirect: '/login' },
    { loggedIn: true, admin: false, redirect: '/layout/menu' },
    { loggedIn: true, admin: true, redirect: null },
  ])(
    'routes a session with admin=$admin and loggedIn=$loggedIn',
    ({ loggedIn, admin, redirect }) => {
      TestBed.configureTestingModule({
        providers: [
          { provide: AuthService, useValue: { isLoggedIn: () => loggedIn, isAdmin: () => admin } },
        ],
      });
      const result = TestBed.runInInjectionContext(() =>
        adminGuard({} as ActivatedRouteSnapshot, {} as RouterStateSnapshot),
      );
      expect(result).toEqual(redirect ? TestBed.inject(Router).parseUrl(redirect) : true);
    },
  );
});

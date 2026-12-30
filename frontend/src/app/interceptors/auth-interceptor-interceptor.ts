import { API_URL } from '../config/api-url';
import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { AuthService } from '../services/auth-service/auth-service';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const api = new URL(API_URL, document.baseURI);
  const target = new URL(req.url, document.baseURI);
  if (api.origin !== target.origin || !target.pathname.startsWith(api.pathname + '/')) {
    return next(req);
  }
  const auth = inject(AuthService);
  const router = inject(Router);

  const request = auth.token
    ? req.clone({ setHeaders: { Authorization: `Bearer ${auth.token}` } })
    : req;

  return next(request).pipe(
    catchError((error) => {
      // 401 = التوكن منتهي أو غير صالح: امسح الجلسة وارجع لتسجيل الدخول
      if (error.status === 401 && auth.isLoggedIn()) {
        auth.logout();
        router.navigateByUrl('/login');
      }
      return throwError(() => error);
    }),
  );
};

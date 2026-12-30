import { TestBed } from '@angular/core/testing';
import { HttpRequest, HttpResponse } from '@angular/common/http';
import { of } from 'rxjs';
import { API_URL } from '../config/api-url';
import { AuthService } from '../services/auth-service/auth-service';
import { authInterceptor } from './auth-interceptor-interceptor';

describe('Restaurant API headers', () => {
  it.each([
    { url: API_URL + '/Dashboard', expected: 'Bearer example' },
    { url: API_URL + '-other/menu', expected: null },
    { url: 'https://example.invalid/api/menu', expected: null },
  ])('limits credentials for $url', ({ url, expected }) => {
    TestBed.configureTestingModule({
      providers: [{ provide: AuthService, useValue: { token: 'example' } }],
    });
    const next = vi.fn((request: HttpRequest<unknown>) => of(new HttpResponse()));
    TestBed.runInInjectionContext(() => authInterceptor(new HttpRequest('GET', url), next));
    expect(next.mock.calls[0][0].headers.get('Authorization')).toBe(expected);
  });
});

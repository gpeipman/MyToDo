import { HttpClient, provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ApiClient, ApiError } from './api-client';
import { AuthService } from './auth-service';

describe('Invalid token handling', () => {
  let api: ApiClient;
  let http: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = new ApiClient(TestBed.inject(HttpClient));
    api.setBaseUrl('http://api.test');
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('notifies onUnauthorized when an authenticated request returns 401', async () => {
    let calls = 0;
    api.onUnauthorized(() => calls++);
    api.setToken('stale-token');

    const pending = api.getLists();
    const req = http.expectOne('http://api.test/api/lists');
    expect(req.request.headers.get('Authorization')).toBe('Bearer stale-token');
    req.flush({ error: 'Authentication required' }, { status: 401, statusText: 'Unauthorized' });

    let thrown: unknown;
    try { await pending; } catch (err) { thrown = err; }
    expect(thrown).toBeInstanceOf(ApiError);
    expect((thrown as ApiError).status).toBe(401);
    expect(calls).toBe(1);
  });

  it('does not notify onUnauthorized when login returns 401', async () => {
    let calls = 0;
    api.onUnauthorized(() => calls++);

    const pending = api.login({ email: 'user@example.com', password: 'wrong' });
    http.expectOne('http://api.test/api/auth/login')
      .flush({ error: 'Invalid email or password.' }, { status: 401, statusText: 'Unauthorized' });

    let thrown: unknown;
    try { await pending; } catch (err) { thrown = err; }
    expect(thrown).toBeInstanceOf(ApiError);
    expect(calls).toBe(0);
  });

  it('markAuthRequired clears the session and notifies the sign-in handler', () => {
    localStorage.setItem('mydoto-session', JSON.stringify({
      userId: 'u1',
      email: 'user@example.com',
      displayName: 'User',
      accessToken: 'stale-token',
      expiresAtUtc: '2027-01-01T00:00:00Z',
    }));
    const auth = new AuthService(api);
    let redirects = 0;
    auth.setSessionExpiredHandler(() => redirects++);
    auth.init();

    expect(auth.session()?.userId).toBe('u1');
    expect(api.getToken()).toBe('stale-token');

    auth.markAuthRequired();

    expect(auth.session()).toBeNull();
    expect(api.getToken()).toBeNull();
    expect(localStorage.getItem('mydoto-session')).toBeNull();
    expect(redirects).toBe(1);
    expect(auth.error()).toBe('Your session expired. Sign in again.');
  });
});

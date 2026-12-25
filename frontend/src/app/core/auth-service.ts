import { signal } from '@angular/core';
import { ApiClient, ApiError } from './api-client';
import type { Session, AuthResponse } from './models';

const SESSION_STORAGE_KEY = 'mydoto-session';

function isExpired(expiresAtUtc: string | null | undefined): boolean {
  if (!expiresAtUtc) return true;
  const ms = Date.parse(expiresAtUtc);
  return Number.isNaN(ms) || ms <= Date.now() + 5000;
}

export class AuthService {
  readonly session = signal<Session | null>(null);
  readonly error = signal<string | null>(null);
  readonly loading = signal(false);
  private expiryTimer: ReturnType<typeof setTimeout> | null = null;
  private sessionExpiredHandler: (() => void) | null = null;

  constructor(private readonly api: ApiClient) {
    this.api.onTokenRefreshed((token, expiresAtUtc) => {
      const current = this.session();
      if (!current?.accessToken) return;
      const next = { ...current, accessToken: token, expiresAtUtc: expiresAtUtc ?? current.expiresAtUtc };
      this.session.set(next);
      this.saveSession(next);
      this.scheduleExpiryCheck(next);
    });
  }

  async init(): Promise<void> {
    this.restoreSession();
  }

  setSessionExpiredHandler(handler: (() => void) | null): void {
    this.sessionExpiredHandler = handler;
  }

  private restoreSession(): void {
    try {
      const raw = localStorage.getItem(SESSION_STORAGE_KEY);
      if (!raw) return;
      const parsed = JSON.parse(raw) as Session | null;
      if (!parsed?.userId || !parsed.accessToken) return;
      if (isExpired(parsed.expiresAtUtc)) {
        this.clearStoredSession();
        this.error.set('Your session expired. Sign in again.');
        return;
      }
      this.api.setToken(parsed.accessToken);
      this.session.set(parsed);
      this.scheduleExpiryCheck(parsed);
    } catch {
      this.clearStoredSession();
    }
  }

  private saveSession(session: Session): void {
    try { localStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(session)); } catch { /* ignore */ }
  }
  private clearStoredSession(): void {
    try { localStorage.removeItem(SESSION_STORAGE_KEY); } catch { /* ignore */ }
  }
  private scheduleExpiryCheck(session: Session): void {
    if (this.expiryTimer) { clearTimeout(this.expiryTimer); this.expiryTimer = null; }
    if (!session.expiresAtUtc) return;
    const ms = Date.parse(session.expiresAtUtc);
    if (Number.isNaN(ms)) return;
    this.expiryTimer = setTimeout(() => {
      const current = this.session();
      if (current && isExpired(current.expiresAtUtc)) this.requireSignIn();
    }, Math.max(0, ms - Date.now() + 10));
  }

  async register(email: string, password: string, displayName: string): Promise<Session> {
    this.loading.set(true); this.error.set(null);
    try { return this.applyAuthResponse(await this.api.register({ email, password, displayName })); }
    catch (err) { const m = this.message(err); this.error.set(m); throw err; }
    finally { this.loading.set(false); }
  }

  async signIn(email: string, password: string): Promise<Session> {
    this.loading.set(true); this.error.set(null);
    try { return this.applyAuthResponse(await this.api.login({ email, password })); }
    catch (err) { const m = this.message(err); this.error.set(m); throw err; }
    finally { this.loading.set(false); }
  }

  signOut(): void {
    this.api.setToken(null);
    this.session.set(null);
    this.error.set(null);
    this.clearStoredSession();
    if (this.expiryTimer) { clearTimeout(this.expiryTimer); this.expiryTimer = null; }
  }

  requireSignIn(reason?: string): void {
    this.api.setToken(null);
    const s = this.session();
    this.session.set(null);
    this.clearStoredSession();
    if (this.expiryTimer) { clearTimeout(this.expiryTimer); this.expiryTimer = null; }
    this.error.set(reason ?? (s ? 'Your session expired. Sign in again.' : null));
    this.sessionExpiredHandler?.();
  }

  hasValidToken(): boolean {
    const s = this.session();
    return !!s?.accessToken && !isExpired(s.expiresAtUtc);
  }
  markAuthRequired(reason?: string): void { this.requireSignIn(reason ?? 'Your session expired. Sign in again.'); }

  private applyAuthResponse(response: AuthResponse): Session {
    const session: Session = {
      userId: response.profile.id,
      email: response.profile.email,
      displayName: response.profile.displayName,
      accessToken: response.accessToken,
      expiresAtUtc: response.expiresAtUtc ?? null,
    };
    this.api.setToken(session.accessToken);
    this.session.set(session);
    this.saveSession(session);
    this.scheduleExpiryCheck(session);
    return session;
  }

  private message(err: unknown): string {
    if (err instanceof ApiError) {
      if (err.status === 401) return 'Invalid email or password.';
      if (err.status === 0) return 'Cannot reach server. Check your connection and try again.';
      return err.message;
    }
    if (err instanceof Error) return err.message;
    return 'Authentication failed.';
  }
}

import { inject } from '@angular/core';
import { CanMatchFn, Router } from '@angular/router';
import { AppState } from './core/app-state';
import { AuthService } from './core/auth-service';
import { isExpired } from './core/models';

export const authGuard: CanMatchFn = async () => {
  const auth = inject(AuthService);
  const state = inject(AppState);
  const router = inject(Router);

  // Ensure session is restored (idempotent).
  if (!auth.session()) {
    await auth.init();
    const session = auth.session();
    if (session?.userId) state.activeUserId.set(session.userId);
  }

  const session = auth.session();
  const ok = !!session && !!session.accessToken && !isExpired(session.expiresAtUtc);
  return ok ? true : router.createUrlTree(['/login']);
};

export const guestGuard: CanMatchFn = async () => {
  const auth = inject(AuthService);
  const state = inject(AppState);
  const router = inject(Router);

  if (!auth.session()) {
    await auth.init();
    const session = auth.session();
    if (session?.userId) state.activeUserId.set(session.userId);
  }

  const session = auth.session();
  const ok = !!session && !!session.accessToken && !isExpired(session.expiresAtUtc);
  return ok ? router.createUrlTree(['/tasks', 'all']) : true;
};

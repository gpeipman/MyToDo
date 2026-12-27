import { ChangeDetectionStrategy, Component, OnDestroy, computed, inject, signal } from '@angular/core';
import { Router, RouterOutlet } from '@angular/router';
import { AppState } from './core/app-state';
import { AuthService } from './core/auth-service';
import { EditorService } from './core/editor-service';
import { TaskService } from './core/task-service';
import { Sidebar } from './sidebar';
import { TaskEditor } from './task-editor';
import { setSignalValue, themeOf } from './app-adapters';

@Component({
  selector: 'app-shell',
  imports: [Sidebar, TaskEditor, RouterOutlet],
  templateUrl: './app-shell.html',
  styleUrl: './app-shell.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AppShell implements OnDestroy {
  protected readonly state = inject(AppState);
  protected readonly auth = inject(AuthService);
  protected readonly task = inject(TaskService);
  protected readonly editor = inject(EditorService);
  private readonly router = inject(Router);

  protected readonly sidebarOpen = signal(false);
  protected readonly isDark = computed(() => themeOf(this.state.theme()) === 'dark');
  private syncTimerId: ReturnType<typeof setInterval> | null = null;
  private readonly onVisibilityChange = () => {
    if (document.visibilityState === 'visible') void this.refreshFromServer('focus');
  };
  private readonly onWindowFocus = () => void this.refreshFromServer('focus');
  private readonly onPageShow = () => void this.refreshFromServer('focus');

  constructor() {
    const savedTheme = this.readSavedTheme();
    if (savedTheme) setSignalValue(this.state.theme, savedTheme);
    this.applyTheme(this.state.theme());

    this.auth.setSessionExpiredHandler(() => {
      this.stopAutoSync();
      void this.router.navigate(['/login']);
    });
    void this.loadSessionAndData();
  }

  protected toggleSidebar(): void { this.sidebarOpen.update((open) => !open); }
  protected closeSidebar(): void { this.sidebarOpen.set(false); }

  protected toggleTheme(): void {
    const next = this.isDark() ? 'light' : 'dark';
    setSignalValue(this.state.theme, next);
    this.applyTheme(next);
  }

  /** One straightforward flow: restore session, then read lists/tasks/subtasks once from the API. */
  private async loadSessionAndData(): Promise<void> {
    await this.auth.init();
    if (!this.auth.hasValidToken()) {
      this.auth.requireSignIn();
      await this.router.navigate(['/login']);
      return;
    }
    const session = this.auth.session();
    if (!session?.userId) {
      this.auth.requireSignIn();
      await this.router.navigate(['/login']);
      return;
    }
    setSignalValue(this.state.activeUserId, session.userId);
    try {
      await this.task.load(session.userId);
      this.startAutoSync();
    } catch {
      // Initial load failed; keep UI state and retry on next interval/focus.
      this.startAutoSync();
    }
  }

  private startAutoSync(): void {
    if (this.syncTimerId) return;
    document.addEventListener('visibilitychange', this.onVisibilityChange);
    window.addEventListener('focus', this.onWindowFocus);
    window.addEventListener('pageshow', this.onPageShow);
    this.syncTimerId = setInterval(() => {
      void this.refreshFromServer('interval');
    }, 30000);
  }

  private stopAutoSync(): void {
    if (this.syncTimerId) {
      clearInterval(this.syncTimerId);
      this.syncTimerId = null;
    }
    document.removeEventListener('visibilitychange', this.onVisibilityChange);
    window.removeEventListener('focus', this.onWindowFocus);
    window.removeEventListener('pageshow', this.onPageShow);
  }

  private async refreshFromServer(reason: 'interval' | 'focus'): Promise<void> {
    if (!this.auth.hasValidToken() || !this.task.userId) return;
    try {
      await this.task.refresh({ delta: true, requestedAtMs: Date.now() });
    } catch {
      // Preserve current UI state; next interval/focus will retry.
      if (reason === 'focus') return;
    }
  }

  ngOnDestroy(): void {
    this.stopAutoSync();
  }

  private applyTheme(theme: 'light' | 'dark'): void {
    document.documentElement.dataset['theme'] = theme;
    try { localStorage.setItem('mydoto-theme', theme); } catch { /* ignore */ }
  }

  private readSavedTheme(): 'light' | 'dark' | null {
    try { const value = localStorage.getItem('mydoto-theme'); return value === 'dark' || value === 'light' ? value : null; } catch { return null; }
  }
}

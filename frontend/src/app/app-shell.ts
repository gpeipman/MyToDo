import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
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
export class AppShell {
  protected readonly state = inject(AppState);
  protected readonly auth = inject(AuthService);
  protected readonly task = inject(TaskService);
  protected readonly editor = inject(EditorService);
  private readonly router = inject(Router);

  protected readonly sidebarOpen = signal(false);
  protected readonly isDark = computed(() => themeOf(this.state.theme()) === 'dark');

  constructor() {
    const savedTheme = this.readSavedTheme();
    if (savedTheme) setSignalValue(this.state.theme, savedTheme);
    this.applyTheme(this.state.theme());

    this.auth.setSessionExpiredHandler(() => void this.router.navigate(['/login']));
    void this.loadSessionAndData();
  }

  protected toggleSidebar(): void { this.sidebarOpen.update((open) => !open); }
  protected closeSidebar(): void { this.sidebarOpen.set(false); }

  protected toggleTheme(): void {
    const next = this.isDark() ? 'light' : 'dark';
    setSignalValue(this.state.theme, next);
    this.applyTheme(next);
  }

  /** One straightforward flow: restore session, then read lists and tasks once from the API. */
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
    } catch {
      // Error is exposed by TaskService; no automatic retry loop.
    }
  }

  private applyTheme(theme: 'light' | 'dark'): void {
    document.documentElement.dataset['theme'] = theme;
    try { localStorage.setItem('mydoto-theme', theme); } catch { /* ignore */ }
  }

  private readSavedTheme(): 'light' | 'dark' | null {
    try { const value = localStorage.getItem('mydoto-theme'); return value === 'dark' || value === 'light' ? value : null; } catch { return null; }
  }
}

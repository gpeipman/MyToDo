import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { toSignal } from '@angular/core/rxjs-interop';
import { AppState } from './core/app-state';
import { AuthService } from './core/auth-service';
import { setSignalValue } from './app-adapters';

@Component({
  selector: 'app-auth',
  imports: [RouterLink],
  templateUrl: './auth.html',
  styleUrl: './auth.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Auth {
  protected readonly auth = inject(AuthService);
  protected readonly state = inject(AppState);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly data = toSignal(this.route.data, { initialValue: this.route.snapshot.data });

  protected readonly mode = computed<'login' | 'register'>(() => (this.data()['mode'] === 'register' ? 'register' : 'login'));
  protected readonly isLogin = computed(() => this.mode() === 'login');
  protected readonly email = signal('');
  protected readonly password = signal('');
  protected readonly displayName = signal('');
  protected readonly busy = computed(() => this.auth.loading());
  protected readonly errorText = computed(() => this.auth.error() ?? '');

  protected onEmail(event: Event): void { this.email.set(this.inputValue(event)); }
  protected onPassword(event: Event): void { this.password.set(this.inputValue(event)); }
  protected onDisplayName(event: Event): void { this.displayName.set(this.inputValue(event)); }

  protected submitForm(event: Event): void {
    event.preventDefault();
    void this.submit();
  }

  private async submit(): Promise<void> {
    try {
      if (this.mode() === 'login') {
        await this.auth.signIn(this.email().trim(), this.password());
      } else {
        await this.auth.register(this.email().trim(), this.password(), this.displayName().trim());
      }
      const session = this.auth.session();
      if (session?.userId) setSignalValue(this.state.activeUserId, session.userId);
      this.password.set('');
      await this.router.navigate(['/tasks', 'all']);
    } catch {
      // error shown via auth.error
    }
  }

  private inputValue(event: Event): string { return event.target instanceof HTMLInputElement ? event.target.value : ''; }
}

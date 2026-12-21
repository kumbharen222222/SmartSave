import { Component, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { AuthService } from '../core/auth.service';

@Component({
  standalone: true,
  imports: [FormsModule, RouterLink],
  template: `
    <main class="auth-shell">
      <section class="auth-card">
        <a class="brand" routerLink="/"><span class="brand-mark">S</span> SmartSave</a>
        <p class="eyebrow">YOUR MONEY, MOVING FORWARD</p>
        <h1>{{ isRegister ? 'Create your account' : 'Welcome back' }}</h1>
        <p class="muted">{{ isRegister ? 'Start building a brighter financial future.' : 'Sign in to your secure banking dashboard.' }}</p>
        @if (error) { <div class="notice error">{{ error }}</div> }
        <form (ngSubmit)="submit()">
          @if (isRegister) {
            <label>Full name<input name="name" [(ngModel)]="name" autocomplete="name" required /></label>
          }
          <label>Email address<input name="email" type="email" [(ngModel)]="email" autocomplete="email" required /></label>
          <label>Password<input name="password" type="password" [(ngModel)]="password" [attr.autocomplete]="isRegister ? 'new-password' : 'current-password'" required minlength="6" /></label>
          <button class="button primary wide" [disabled]="busy">{{ busy ? 'Please wait…' : (isRegister ? 'Create account' : 'Sign in securely') }}</button>
        </form>
        <p class="auth-switch">
          {{ isRegister ? 'Already a member?' : 'New to SmartSave?' }}
          <a [routerLink]="isRegister ? '/login' : '/register'">{{ isRegister ? 'Sign in' : 'Create an account' }}</a>
        </p>
        <div class="security-note">🔒 Your banking data is protected and encrypted.</div>
      </section>
    </main>
  `
})
export class AuthPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  readonly isRegister = inject(ActivatedRoute).snapshot.data['mode'] === 'register';
  name = '';
  email = '';
  password = '';
  error = '';
  busy = false;

  async submit(): Promise<void> {
    this.busy = true;
    this.error = '';
    try {
      if (this.isRegister) await this.auth.register(this.name, this.email, this.password);
      else await this.auth.login(this.email, this.password);
      await this.router.navigateByUrl('/');
    } catch (error) {
      this.error = apiError(error);
    } finally {
      this.busy = false;
    }
  }
}

export function apiError(error: unknown): string {
  const body = (error as { error?: unknown })?.error;
  if (typeof body === 'string') return body;
  if (body && typeof body === 'object' && 'title' in body) return String((body as { title: unknown }).title);
  return 'We could not complete that request. Please try again.';
}

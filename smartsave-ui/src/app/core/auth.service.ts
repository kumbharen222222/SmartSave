import { computed, Injectable, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { AuthResponse } from './models';

const SESSION_KEY = 'smartsave.session';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly current = signal<AuthResponse | null>(this.readSession());
  readonly user = this.current.asReadonly();
  readonly isAdmin = computed(() => this.current()?.role === 'Admin');

  constructor(private readonly http: HttpClient) {}

  async login(email: string, password: string): Promise<void> {
    const response = await firstValueFrom(this.http.post<AuthResponse>('/api/auth/login', { email, password }));
    this.save(response);
  }

  async register(name: string, email: string, password: string): Promise<void> {
    const response = await firstValueFrom(this.http.post<AuthResponse>('/api/auth/register', { name, email, password }));
    this.save(response);
  }

  logout(): void {
    localStorage.removeItem(SESSION_KEY);
    this.current.set(null);
  }

  private save(response: AuthResponse): void {
    localStorage.setItem(SESSION_KEY, JSON.stringify(response));
    this.current.set(response);
  }

  private readSession(): AuthResponse | null {
    try {
      const value = localStorage.getItem(SESSION_KEY);
      return value ? JSON.parse(value) as AuthResponse : null;
    } catch {
      localStorage.removeItem(SESSION_KEY);
      return null;
    }
  }
}

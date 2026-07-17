import { Injectable, computed, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, tap } from 'rxjs';

import { environment } from '../../../environments/environment';
import { AuthResult, LoginRequest } from './auth.models';

const STORAGE_KEY = 'roombooking_auth';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);

  private readonly session = signal<AuthResult | null>(this.readStoredSession());

  readonly currentUserName = computed(() => this.session()?.userName ?? null);

  readonly isAuthenticated = computed(() => {
    const session = this.session();
    if (!session) return false;
    return new Date(session.expiresAtUtc).getTime() > Date.now();
  });

  token(): string | null {
    return this.session()?.token ?? null;
  }

  login(userName: string, password: string): Observable<AuthResult> {
    const request: LoginRequest = { userName, password };
    return this.http
      .post<AuthResult>(`${environment.apiUrl}/auth/login`, request)
      .pipe(tap((result) => this.setSession(result)));
  }

  logout(): void {
    this.session.set(null);
    localStorage.removeItem(STORAGE_KEY);
  }

  private setSession(result: AuthResult): void {
    this.session.set(result);
    localStorage.setItem(STORAGE_KEY, JSON.stringify(result));
  }

  private readStoredSession(): AuthResult | null {
    try {
      const raw = localStorage.getItem(STORAGE_KEY);
      return raw ? (JSON.parse(raw) as AuthResult) : null;
    } catch {
      return null;
    }
  }
}

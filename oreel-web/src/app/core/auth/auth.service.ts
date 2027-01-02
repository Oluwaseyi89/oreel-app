import { HttpClient } from '@angular/common/http';
import { Injectable, PLATFORM_ID, computed, inject, signal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { Observable, catchError, finalize, firstValueFrom, map, of, shareReplay } from 'rxjs';
import { SessionResponse, UserProfileDto } from '../api/api.models';
import { apiPath } from '../api/api-paths';

export type UserProfile = UserProfileDto;

export interface ProfileChanges {
  displayName?: string;
  preferredCurrency?: string;
}

/**
 * The signed-in shopper. oreel-api keeps the session in HttpOnly cookies, so this service never
 * sees or stores a token: it only tracks who is signed in, as reported by the API.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));

  private readonly current = signal<UserProfile | null>(null);
  private readonly resolved = signal(false);
  private restoring?: Promise<UserProfile | null>;
  private refreshing?: Observable<boolean>;

  readonly user = this.current.asReadonly();
  readonly isSignedIn = computed(() => this.current() !== null);
  /** True once we know whether a session exists. */
  readonly ready = this.resolved.asReadonly();

  /** Asks the API who owns the session cookie, if anyone. Runs once; later calls share the result. */
  restore(): Promise<UserProfile | null> {
    if (!this.isBrowser) {
      this.resolved.set(true);
      return Promise.resolve(null);
    }

    this.restoring ??= firstValueFrom(
      this.http.get<UserProfile>(apiPath('me')).pipe(
        catchError(() => of(null)),
        map((user) => {
          this.current.set(user);
          this.resolved.set(true);
          return user;
        }),
      ),
    );
    return this.restoring;
  }

  async login(email: string, password: string): Promise<UserProfile> {
    return this.start(this.http.post<SessionResponse>(apiPath('auth/login'), { email, password }));
  }

  async register(displayName: string, email: string, password: string): Promise<UserProfile> {
    return this.start(this.http.post<SessionResponse>(apiPath('auth/register'), { displayName, email, password }));
  }

  /** Ends the session server-side (revoking the refresh token) and always clears it locally. */
  async logout(): Promise<void> {
    try {
      await firstValueFrom(this.http.post(apiPath('auth/logout'), null));
    } catch {
      /* the cookies expire on their own; the local session ends regardless */
    }
    this.markSignedOut();
  }

  async updateProfile(changes: ProfileChanges): Promise<UserProfile> {
    const user = await firstValueFrom(this.http.patch<UserProfile>(apiPath('me'), changes));
    this.current.set(user);
    return user;
  }

  /**
   * Renews the session from the refresh cookie. Concurrent callers share one request, so a burst of
   * expired calls rotates the refresh token only once.
   */
  refreshSession(): Observable<boolean> {
    this.refreshing ??= this.http.post<SessionResponse>(apiPath('auth/refresh'), null).pipe(
      map((session) => {
        this.current.set(session.user);
        return true;
      }),
      catchError(() => {
        this.markSignedOut();
        return of(false);
      }),
      finalize(() => (this.refreshing = undefined)),
      shareReplay(1),
    );
    return this.refreshing;
  }

  markSignedOut(): void {
    this.current.set(null);
    this.resolved.set(true);
  }

  private async start(request: Observable<SessionResponse>): Promise<UserProfile> {
    const session = await firstValueFrom(request);
    this.current.set(session.user);
    this.resolved.set(true);
    this.restoring = Promise.resolve(session.user);
    return session.user;
  }
}

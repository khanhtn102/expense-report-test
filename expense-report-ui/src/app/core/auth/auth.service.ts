import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { BehaviorSubject, Observable, tap, switchMap, of } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  AuthenticationDto,
  CredentialSignInRequest,
  IdentityDto,
  LogoutRequest,
  RegisterCredentialRequest,
  SignInRequest,
} from '../models/auth.models';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private _isAuthenticated$ = new BehaviorSubject<boolean>(this.hasToken());
  private _scopes: string[] = [];

  isAuthenticated$ = this._isAuthenticated$.asObservable();

  constructor(
    private http: HttpClient,
    private router: Router
  ) {}

  signIn(email: string, password: string): Observable<AuthenticationDto> {
    const body: CredentialSignInRequest = { email, password };
    return this.http
      .post<AuthenticationDto>(`${environment.apiUrl}/auth/credential/signin`, body)
      .pipe(
        tap((dto) => this.storeTokens(dto)),
        switchMap((dto) => this.fetchScopes().pipe(switchMap(() => of(dto))))
      );
  }

  exchangeCode(code: string): Observable<AuthenticationDto> {
    const body: SignInRequest = { code };
    return this.http.post<AuthenticationDto>(`${environment.apiUrl}/auth/signin`, body).pipe(
      tap((dto) => this.storeTokens(dto)),
      switchMap((dto) => this.fetchScopes().pipe(switchMap(() => of(dto))))
    );
  }

  register(email: string, password: string): Observable<void> {
    const body: RegisterCredentialRequest = { email, password };
    return this.http.post<void>(`${environment.apiUrl}/auth/credential/register`, body);
  }

  ssoRedirect(): void {
    this.http
      .get<IdentityDto>(`${environment.apiUrl}/auth/identity-configuration`)
      .subscribe((config) => {
        window.location.href = config.authorizeUri;
      });
  }

  fetchScopes(): Observable<string[]> {
    return this.http.get<string[]>(`${environment.apiUrl}/auth/scopes`).pipe(
      tap((scopes) => {
        this._scopes = scopes;
      })
    );
  }

  logout(): void {
    const sessionId = this.getSessionId();
    if (sessionId) {
      const body: LogoutRequest = { sessionId };
      this.http.post(`${environment.apiUrl}/auth/logout`, body).subscribe();
    }
    this.clearTokens();
    this.router.navigate(['/login']);
  }

  hasScope(scope: string): boolean {
    return this._scopes.includes(scope);
  }

  get isAuthenticated(): boolean {
    return this._isAuthenticated$.value;
  }

  get scopes(): string[] {
    return this._scopes;
  }

  getAccessToken(): string | null {
    return localStorage.getItem('access_token');
  }

  getSessionId(): string | null {
    return localStorage.getItem('session_id');
  }

  getUserEmail(): string | null {
    const idToken = localStorage.getItem('id_token');
    if (!idToken) return null;
    try {
      const payload = JSON.parse(atob(idToken.split('.')[1]));
      return payload.email || null;
    } catch {
      return null;
    }
  }

  private storeTokens(dto: AuthenticationDto): void {
    if (dto.access_token) localStorage.setItem('access_token', dto.access_token);
    if (dto.id_token) localStorage.setItem('id_token', dto.id_token);
    if (dto.session_id) localStorage.setItem('session_id', dto.session_id);
    this._isAuthenticated$.next(true);
  }

  clearTokens(): void {
    localStorage.removeItem('access_token');
    localStorage.removeItem('id_token');
    localStorage.removeItem('session_id');
    this._scopes = [];
    this._isAuthenticated$.next(false);
  }

  private hasToken(): boolean {
    return !!localStorage.getItem('access_token');
  }
}

import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { BehaviorSubject, Observable, catchError, firstValueFrom, tap, throwError } from 'rxjs';
import { selfHostedConstants } from '../constants/selfhosted-constants';
import { ConfigService } from './config.service';
import { UserTokenModel } from '../models/UserModel';
import { JwtPayload, jwtDecode } from 'jwt-decode';

// Refresh a token this long before it expires, so a request never carries an expired one.
const EXPIRY_MARGIN_MS = 10000;

@Injectable({
  providedIn: 'root',
})
export class AuthService {
  private accessTokenKey = 'access_token';
  private refreshTokenKey = 'refresh_token';
  private isAuthenticatedSubject = new BehaviorSubject<boolean>(
    this.hasToken()
  );

  constructor(private http: HttpClient, private configService: ConfigService) { }

  private getBaseUrl(): string {
    return this.configService.getConfig()?.apiBaseUrl ?? '';
  }

  public hasToken(): boolean {
    return !!localStorage.getItem(this.accessTokenKey);
  }

  public getAccessToken(): string | null {
    return localStorage.getItem(this.accessTokenKey);
  }

  public getRefreshToken = () => {
    return localStorage.getItem(this.refreshTokenKey);
  }

  /**
   * Returns an access token that has not expired, refreshing it first when needed.
   * The SignalR client calls this before every connect and reconnect.
   */
  public async getValidAccessToken(): Promise<string> {
    const accessToken = this.getAccessToken();
    if (accessToken && !this.isExpired(accessToken)) {
      return accessToken;
    }

    try {
      const tokens = await firstValueFrom(this.refreshToken());
      return tokens.accessToken;
    } catch {
      return '';
    }
  }

  public setToken(token: string, refreshToken: string): void {
    localStorage.setItem(this.accessTokenKey, token);
    localStorage.setItem(this.refreshTokenKey, refreshToken);
    this.isAuthenticatedSubject.next(true);
  }

  public removeToken(): void {
    localStorage.removeItem(this.accessTokenKey);
    localStorage.removeItem(this.refreshTokenKey);
    this.isAuthenticatedSubject.next(false);
  }

  public currentUserId(): any {
    const accessToken = this.getAccessToken();
    if (accessToken) {
      const decodedToken = jwtDecode<CustomJwtPayload>(accessToken);

      return decodedToken[
        'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier'
      ];
    }
    return null;
  }

  isAuthenticated(): Observable<boolean> {
    return this.isAuthenticatedSubject.asObservable();
  }

  refreshToken(): Observable<UserTokenModel> {
    const refreshToken = this.getRefreshToken();
    if (!refreshToken) {
      return throwError(() => new Error('Refresh token not found'));
    }

    return this.http
      .post<UserTokenModel>(
        `${this.getBaseUrl()}/${selfHostedConstants.REFRESH_TOKEN_ENDPOINT}`,
        { refreshToken }
      )
      .pipe(
        tap((response: UserTokenModel) => {
          this.setToken(response.accessToken, response.refreshToken);
        }),
        catchError((error: any) => {
          return throwError(() => new Error(error));
        })
      );
  }

  private isExpired(accessToken: string): boolean {
    const { exp } = jwtDecode<JwtPayload>(accessToken);
    return !exp || exp * 1000 < Date.now() + EXPIRY_MARGIN_MS;
  }
}

export interface CustomJwtPayload extends JwtPayload {
  'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier': string;
  'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name': string;
}

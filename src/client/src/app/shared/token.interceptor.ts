import { Injectable } from '@angular/core';
import {
  HttpInterceptor,
  HttpRequest,
  HttpHandler,
  HttpEvent,
  HttpErrorResponse,
} from '@angular/common/http';
import { Observable, throwError } from 'rxjs';
import { catchError, switchMap } from 'rxjs/operators';
import { AuthService } from './auth.service';
import { Router } from '@angular/router';
import { selfHostedConstants } from '../constants/selfhosted-constants';

@Injectable()
export class TokenInterceptor implements HttpInterceptor {
  constructor(private router: Router, private authService: AuthService) { }

  intercept(
    request: HttpRequest<any>,
    next: HttpHandler
  ): Observable<HttpEvent<any>> {
    request = this.addTokenToRequest(request);

    return next.handle(request).pipe(
      catchError((error) => {
        // A failed refresh must not trigger another refresh.
        const isRefreshRequest = request.url.endsWith(selfHostedConstants.REFRESH_TOKEN_ENDPOINT);
        if (error instanceof HttpErrorResponse && error.status === 401 && !isRefreshRequest) {
          return this.handle401Error(request, next);
        } else {
          return throwError(() => error);
        }
      })
    );
  }

  private handle401Error(
    request: HttpRequest<any>,
    next: HttpHandler
  ): Observable<HttpEvent<any>> {
    // Attempt to refresh the access token
    return this.authService.refreshToken().pipe(
      switchMap(() => {
        // If token refresh is successful, retry the original request with the new token
        request = this.addTokenToRequest(request);
        return next.handle(request);
      }),
      catchError((refreshTokenError) => {
        // If token refresh fails, logout the user or handle the error accordingly
        // For simplicity, let's assume we log out the user
        this.authService.removeToken();
        this.router.navigate(['/selfhosted']);
        return throwError(() => refreshTokenError);
      })
    );
  }

  private addTokenToRequest(request: HttpRequest<any>): HttpRequest<any> {
    const accessToken = this.authService.getAccessToken();
    if (accessToken) {
      return request.clone({
        setHeaders: {
          Authorization: `Bearer ${accessToken}`,
        },
      });
    }
    return request;
  }
}

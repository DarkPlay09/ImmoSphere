import { Injectable } from '@angular/core';

const TOKEN_KEY = 'immosphere.auth.token';

@Injectable({
  providedIn: 'root',
})
export class AuthTokenService {
  getToken(): string | null {
    return sessionStorage.getItem(TOKEN_KEY) ?? localStorage.getItem(TOKEN_KEY);
  }

  saveToken(token: string, rememberMe: boolean): void {
    this.clearToken();

    const storage = rememberMe ? localStorage : sessionStorage;
    storage.setItem(TOKEN_KEY, token);
  }

  clearToken(): void {
    sessionStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(TOKEN_KEY);
  }
}

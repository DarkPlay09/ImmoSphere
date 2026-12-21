import { computed, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';

import { beforeEach, describe, expect, it, vi } from 'vitest';

import { routes } from '../../app.routes';

import { NavbarComponent } from '../../layout/header/navbar/navbar.component';
import { AccountLayoutComponent } from '../../layout/account-layout/account-layout.component';

import { authenticatedGuard } from '../auth/guards/authenticated.guard';

import {
  AuthSessionService,
  type AuthSessionStatus,
  type AuthenticatedUser,
} from '../auth/data-access/auth-session.service';

import { PropertyFavoritesStore } from '../../shared/properties/data-access/property-favorites.store';

import { MyFavoritesComponent } from './pages/my-favorites/my-favorites.component';

describe('Navigation des favoris', () => {
  const status = signal<AuthSessionStatus>('authenticated');

  const user = signal<AuthenticatedUser | null>({
    id: 'user-1',
    email: 'test@example.be',
  });

  const count = signal(3);

  const favoritesStatus = signal<'idle' | 'loading' | 'ready' | 'error'>('ready');

  const sessionMock = {
    status,
    user,
    isAuthenticated: computed(() => status() === 'authenticated'),
    displayName: computed(() => user()?.email ?? null),
    refresh: vi.fn(),
  };

  const favoritesMock = {
    count,
    status: favoritesStatus,
    isReady: computed(() => favoritesStatus() === 'ready'),
  };

  let navbar: NavbarComponent;
  let router: Router;

  beforeEach(() => {
    vi.clearAllMocks();

    status.set('authenticated');

    user.set({
      id: 'user-1',
      email: 'test@example.be',
    });

    count.set(3);
    favoritesStatus.set('ready');

    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        {
          provide: AuthSessionService,
          useValue: sessionMock,
        },
        {
          provide: PropertyFavoritesStore,
          useValue: favoritesMock,
        },
      ],
    });

    router = TestBed.inject(Router);

    vi.spyOn(router, 'navigate').mockResolvedValue(true);

    navbar = TestBed.runInInjectionContext(() => new NavbarComponent());
  });

  it('déclare une route protégée pour les favoris', async () => {
    const accountRoute = routes.find((route) => route.path === 'account');

    const favoritesRoute = accountRoute?.children?.find((route) => route.path === 'favorites');

    expect(favoritesRoute?.canActivate).toContain(authenticatedGuard);

    expect(await favoritesRoute?.loadComponent?.()).toBe(MyFavoritesComponent);
  });

  it('ouvre les favoris depuis la navbar', () => {
    navbar.onFavoritesRequested();

    expect(router.navigate).toHaveBeenCalledWith(['/account', 'favorites']);
  });

  it('ferme le menu mobile lors de la navigation', () => {
    navbar.toggleMobileMenu();

    navbar.onFavoritesRequested();

    expect(navbar.isMobileMenuOpen()).toBe(false);
  });

  it('permet au guard de gérer un visiteur anonyme', () => {
    status.set('anonymous');
    user.set(null);

    navbar.onFavoritesRequested();

    expect(router.navigate).toHaveBeenCalledWith(['/account', 'favorites']);
  });

  it('désactive le bouton pendant le chargement', () => {
    favoritesStatus.set('loading');

    navbar.onFavoritesRequested();

    expect(navbar.favoritesDisabled()).toBe(true);
    expect(router.navigate).not.toHaveBeenCalled();
  });

  it('relance la session lorsqu’elle est en erreur', () => {
    status.set('error');

    navbar.onFavoritesRequested();

    expect(sessionMock.refresh).toHaveBeenCalled();
    expect(router.navigate).not.toHaveBeenCalled();
  });

  it('permet d’ouvrir les favoris après une erreur de chargement', () => {
    favoritesStatus.set('error');

    navbar.onFavoritesRequested();

    expect(router.navigate).toHaveBeenCalledWith(['/account', 'favorites']);
  });

  it('affiche le compteur dynamique dans la sidebar', () => {
    const layout = TestBed.runInInjectionContext(() => new AccountLayoutComponent());

    const favoriteLink = () =>
      layout
        .sections()
        .flatMap((section) => section.links)
        .find((link) => link.id === 'favorites');

    expect(favoriteLink()?.route).toBe('/account/favorites');

    expect(favoriteLink()?.count).toBe(3);

    count.set(2);

    expect(favoriteLink()?.count).toBe(2);
  });
});

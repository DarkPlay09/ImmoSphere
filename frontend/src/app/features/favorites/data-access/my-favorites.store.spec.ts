import { computed, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';

import { of, Subject, throwError } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';

import {
  AuthSessionService,
  type AuthenticatedUser,
} from '../../auth/data-access/auth-session.service';

import { PropertyFavoritesApiService } from '../../../shared/properties/data-access/property-favorites-api.service';
import { PropertyFavoritesStore } from '../../../shared/properties/data-access/property-favorites.store';

import type { PropertySearchApiItem } from '../../../shared/properties/models/property-search-api.model';

import { MyFavoritesStore } from './my-favorites.store';

function buildProperty(id: number, prix: number | null): PropertySearchApiItem {
  return {
    id,
    titre: `Bien ${id}`,
    description: null,
    prix,
    codePostal: '4000',
    localite: 'Liège',
    province: 'Liège',
    adresseConfidentielle: true,
    typeBien: 'Maison',
    typeTransaction: 'Vente',
    peb: 'B',
    surfaceHabitable: 120,
    nombreChambres: 3,
    nombreSallesDeBain: 1,
    imagePrincipale: null,
    nombrePhotos: 0,
  };
}

describe('MyFavoritesStore', () => {
  let store: MyFavoritesStore;
  let sharedStore: PropertyFavoritesStore;

  const user = signal<AuthenticatedUser | null>(null);

  const sessionMock = {
    user,
    isAuthenticated: computed(() => user() !== null),
  };

  const apiMock = {
    getFavorites: vi.fn(),
    getFavoriteProperties: vi.fn(),
    addFavorite: vi.fn(),
    removeFavorite: vi.fn(),
  };

  const properties = [buildProperty(1, 300000), buildProperty(2, 150000), buildProperty(3, 250000)];

  function connect(userId = 'user-1'): void {
    user.set({
      id: userId,
      email: `${userId}@example.be`,
    });

    TestBed.tick();
  }

  beforeEach(() => {
    vi.resetAllMocks();

    user.set(null);

    apiMock.getFavorites.mockReturnValue(of([1, 2, 3]));
    apiMock.getFavoriteProperties.mockReturnValue(of(properties));

    apiMock.addFavorite.mockReturnValue(of(undefined));
    apiMock.removeFavorite.mockReturnValue(of(undefined));

    TestBed.configureTestingModule({
      providers: [
        MyFavoritesStore,
        PropertyFavoritesStore,
        {
          provide: PropertyFavoritesApiService,
          useValue: apiMock,
        },
        {
          provide: AuthSessionService,
          useValue: sessionMock,
        },
      ],
    });

    store = TestBed.inject(MyFavoritesStore);
    sharedStore = TestBed.inject(PropertyFavoritesStore);

    TestBed.tick();
  });

  it('ne charge pas les biens sans connexion', () => {
    expect(store.status()).toBe('idle');
    expect(store.properties()).toEqual([]);
    expect(apiMock.getFavoriteProperties).not.toHaveBeenCalled();
  });

  it('charge les informations détaillées des favoris', () => {
    connect();

    expect(store.status()).toBe('ready');
    expect(store.count()).toBe(3);

    expect(store.properties().map((property) => property.id)).toEqual([1, 2, 3]);

    expect(apiMock.getFavoriteProperties).toHaveBeenCalledTimes(1);
  });

  it('affiche un état vide sans favori', () => {
    apiMock.getFavorites.mockReturnValue(of([]));

    connect();

    expect(store.status()).toBe('ready');
    expect(store.isEmpty()).toBe(true);
    expect(store.count()).toBe(0);
    expect(apiMock.getFavoriteProperties).not.toHaveBeenCalled();
  });

  it('trie les favoris par prix croissant', () => {
    connect();

    store.setSort('price-asc');

    expect(store.properties().map((property) => property.id)).toEqual([2, 3, 1]);

    expect(apiMock.getFavoriteProperties).toHaveBeenCalledTimes(1);
  });

  it('trie les favoris par prix décroissant', () => {
    connect();

    store.setSort('price-desc');

    expect(store.properties().map((property) => property.id)).toEqual([1, 3, 2]);
  });

  it('place les biens sans prix à la fin du tri', () => {
    apiMock.getFavoriteProperties.mockReturnValue(
      of([buildProperty(1, null), buildProperty(2, 150000), buildProperty(3, 250000)]),
    );

    connect();

    store.setSort('price-asc');

    expect(store.properties().map((property) => property.id)).toEqual([2, 3, 1]);

    store.setSort('price-desc');

    expect(store.properties().map((property) => property.id)).toEqual([3, 2, 1]);
  });

  it('actualise la liste après le retrait confirmé d’un favori', () => {
    connect();

    apiMock.getFavoriteProperties.mockReturnValue(of([properties[1], properties[2]]));

    sharedStore.toggleFavorite(1);

    TestBed.tick();

    expect(store.count()).toBe(2);

    expect(store.properties().map((property) => property.id)).toEqual([2, 3]);
  });

  it('conserve le favori si son retrait échoue', () => {
    apiMock.removeFavorite.mockReturnValue(throwError(() => new Error('Erreur API')));

    connect();

    sharedStore.toggleFavorite(1);

    TestBed.tick();

    expect(store.count()).toBe(3);
    expect(apiMock.getFavoriteProperties).toHaveBeenCalledTimes(1);
  });

  it('gère une erreur et permet de relancer le chargement', () => {
    apiMock.getFavoriteProperties
      .mockReturnValueOnce(throwError(() => new Error('Erreur API')))
      .mockReturnValueOnce(of(properties));

    connect();

    expect(store.status()).toBe('error');

    store.retry();

    TestBed.tick();

    expect(store.status()).toBe('ready');
    expect(store.count()).toBe(3);
  });

  it('ne conserve pas les favoris après déconnexion', () => {
    connect();

    user.set(null);

    TestBed.tick();

    expect(store.status()).toBe('idle');
    expect(store.properties()).toEqual([]);
    expect(store.count()).toBe(0);
  });

  it('ignore une ancienne réponse après un changement de compte', () => {
    const response = new Subject<PropertySearchApiItem[]>();

    apiMock.getFavorites.mockReturnValueOnce(of([1, 2, 3])).mockReturnValueOnce(of([8]));

    apiMock.getFavoriteProperties
      .mockReturnValueOnce(response)
      .mockReturnValueOnce(of([buildProperty(8, 200000)]));

    connect('user-1');

    expect(store.isLoading()).toBe(true);

    connect('user-2');

    response.next(properties);
    response.complete();

    TestBed.tick();

    expect(store.properties().map((property) => property.id)).toEqual([8]);
  });
});

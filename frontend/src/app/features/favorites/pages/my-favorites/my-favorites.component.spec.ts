import { computed, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { beforeEach, describe, expect, it, vi } from 'vitest';

import type { PropertySearchResult } from '../../../../shared/properties/models/property-search-result.model';

import { MyFavoritesStore } from '../../data-access/my-favorites.store';
import { MyFavoritesComponent } from './my-favorites.component';

describe('MyFavoritesComponent', () => {
  let component: MyFavoritesComponent;

  const properties = signal<PropertySearchResult[]>([]);

  const storeMock = {
    properties,
    count: computed(() => properties().length),
    setSort: vi.fn(),
  };

  beforeEach(() => {
    vi.clearAllMocks();

    properties.set(
      Array.from({ length: 8 }, (_, index): PropertySearchResult => ({
        id: index + 1,
        title: `Bien ${index + 1}`,
        price: 200000,
        city: 'Liège',
        postalCode: '4000',
        addressVisibility: 'city-only',
        imageUrl: '/logo/logo-immosphere.png',
        transactionType: 'sale',
        bedrooms: 3,
        bathrooms: 1,
        areaM2: 120,
        isVisit360: false,
      })),
    );


    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        {
          provide: MyFavoritesStore,
          useValue: storeMock,
        },
      ],
    });

    component = TestBed.runInInjectionContext(() => new MyFavoritesComponent());
  });

  it('utilise la grille par défaut', () => {
    expect(component.view()).toBe('grid');
  });

  it('permet de passer en mode liste', () => {
    component.setView('list');

    expect(component.view()).toBe('list');
  });

  it('affiche six biens par page', () => {
    expect(component.visibleProperties()).toHaveLength(6);
    expect(component.pageCount()).toBe(2);
  });

  it('affiche les biens de la deuxième page', () => {
    component.changePage({
      page: 2,
      pageSize: 6,
    });

    expect(component.visibleProperties().map((property) => property.id)).toEqual([7, 8]);
  });

  it('revient à une page valide après suppression', () => {
    component.changePage({
      page: 2,
      pageSize: 6,
    });

    properties.update((items) => items.slice(0, 6));

    expect(component.page()).toBe(1);
    expect(component.visibleProperties()).toHaveLength(6);
  });

  it('revient à la première page après un changement de tri', () => {
    component.changePage({
      page: 2,
      pageSize: 6,
    });

    component.changeSort('price-desc');

    expect(storeMock.setSort).toHaveBeenCalledWith('price-desc');

    expect(component.page()).toBe(1);
  });

  it('ignore un tri invalide', () => {
    component.changeSort('invalid');

    expect(storeMock.setSort).not.toHaveBeenCalled();
  });

  it('ignore un numéro de page invalide', () => {
    component.changePage({
      page: 99,
      pageSize: 6,
    });

    expect(component.page()).toBe(1);
  });
});

import { computed, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';

import { afterEach, beforeEach, describe, expect, it } from 'vitest';

import {
  AuthSessionService,
  type AuthenticatedUser,
} from '../../auth/data-access/auth-session.service';

import { PropertyViewHistoryService } from './property-view-history.service';

describe('PropertyViewHistoryService', () => {
  let service: PropertyViewHistoryService;

  const user = signal<AuthenticatedUser | null>(null);

  const firstUserKey = 'immosphere.property-history.history-test-1';
  const secondUserKey = 'immosphere.property-history.history-test-2';

  function connect(id = 'history-test-1'): void {
    user.set({
      id,
      email: `${id}@example.be`,
    });
  }

  function clearStorage(): void {
    localStorage.removeItem(firstUserKey);
    localStorage.removeItem(secondUserKey);
  }

  beforeEach(() => {
    clearStorage();

    user.set(null);

    TestBed.configureTestingModule({
      providers: [
        PropertyViewHistoryService,
        {
          provide: AuthSessionService,
          useValue: {
            user,
            isAuthenticated: computed(() => user() !== null),
          },
        },
      ],
    });

    service = TestBed.inject(PropertyViewHistoryService);
  });

  afterEach(() => {
    clearStorage();
  });

  it('ne conserve aucune consultation pour un visiteur anonyme', () => {
    service.record(1);

    expect(service.entries()).toEqual([]);
  });

  it('enregistre une consultation', () => {
    connect();

    service.record(1);

    expect(service.count()).toBe(1);
    expect(service.entries()[0].propertyId).toBe(1);
    expect(service.entries()[0].viewedAt).toBeTruthy();
  });

  it('enregistre les consultations dans le stockage local', () => {
    connect();

    service.record(3);

    const stored = JSON.parse(localStorage.getItem(firstUserKey)!);

    expect(stored[0].propertyId).toBe(3);
  });

  it('restaure un historique précédemment enregistré', () => {
    localStorage.setItem(
      firstUserKey,
      JSON.stringify([
        {
          propertyId: 7,
          viewedAt: '2026-12-14T10:00:00Z',
        },
      ]),
    );

    connect();

    expect(service.entries()[0].propertyId).toBe(7);
  });

  it('place la consultation la plus récente en premier', () => {
    connect();

    service.record(1);
    service.record(2);
    service.record(3);

    expect(service.entries().map((entry) => entry.propertyId)).toEqual([3, 2, 1]);
  });

  it('évite les doublons', () => {
    connect();

    service.record(1);
    service.record(2);
    service.record(1);

    expect(service.entries().map((entry) => entry.propertyId)).toEqual([1, 2]);
  });

  it('conserve dix consultations maximum', () => {
    connect();

    for (let id = 1; id <= 12; id++) {
      service.record(id);
    }

    expect(service.count()).toBe(10);
    expect(service.entries()[0].propertyId).toBe(12);
    expect(service.entries()[9].propertyId).toBe(3);
  });

  it('ignore les identifiants invalides', () => {
    connect();

    service.record(-1);
    service.record(0);
    service.record(1.5);
    service.record(Number.NaN);

    expect(service.entries()).toEqual([]);
  });

  it('sépare les historiques des différents comptes', () => {
    connect('history-test-1');
    service.record(1);

    connect('history-test-2');

    expect(service.entries()).toEqual([]);

    service.record(2);

    connect('history-test-1');

    expect(service.entries().map((entry) => entry.propertyId)).toEqual([1]);
  });

  it('masque l’historique après déconnexion', () => {
    connect();

    service.record(1);
    user.set(null);

    expect(service.entries()).toEqual([]);
  });

  it('efface uniquement l’historique du compte connecté', () => {
    connect('history-test-1');
    service.record(1);

    connect('history-test-2');
    service.record(2);

    service.clear();

    expect(service.entries()).toEqual([]);
    expect(localStorage.getItem(secondUserKey)).toBeNull();

    connect('history-test-1');

    expect(service.count()).toBe(1);
  });

  it('gère un historique local corrompu', () => {
    localStorage.setItem(firstUserKey, 'invalid-json');

    connect();

    expect(service.entries()).toEqual([]);
  });
});

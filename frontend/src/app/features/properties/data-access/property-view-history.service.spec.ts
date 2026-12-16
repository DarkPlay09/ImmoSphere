import { computed, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';

import { of, Subject, throwError } from 'rxjs';

import { beforeEach, describe, expect, it, vi } from 'vitest';

import {
  AuthSessionService,
  type AuthenticatedUser,
} from '../../auth/data-access/auth-session.service';

import {
  PropertyViewHistoryApiService,
  type PropertyViewHistoryEntry,
} from './property-view-history-api.service';

import { PropertyViewHistoryService } from './property-view-history.service';

describe('PropertyViewHistoryService', () => {
  let service: PropertyViewHistoryService;

  const user = signal<AuthenticatedUser | null>(null);

  const api = {
    getHistory: vi.fn(),
    record: vi.fn(),
    clear: vi.fn(),
  };

  const firstEntry: PropertyViewHistoryEntry = {
    propertyId: 5,
    viewedAt: '2026-12-16T10:00:00Z',
  };

  const secondEntry: PropertyViewHistoryEntry = {
    propertyId: 8,
    viewedAt: '2026-12-16T11:00:00Z',
  };

  beforeEach(() => {
    user.set(null);

    api.getHistory.mockReset();
    api.record.mockReset();
    api.clear.mockReset();

    api.getHistory.mockReturnValue(of([]));
    api.record.mockReturnValue(of(undefined));
    api.clear.mockReturnValue(of(undefined));

    TestBed.configureTestingModule({
      providers: [
        {
          provide: AuthSessionService,
          useValue: {
            user,
            isAuthenticated: computed(() => user() !== null),
          },
        },
        {
          provide: PropertyViewHistoryApiService,
          useValue: api,
        },
      ],
    });

    service = TestBed.inject(PropertyViewHistoryService);

    TestBed.tick();
  });

  function connect(id = 'user-1'): void {
    user.set({
      id,
      email: `${id}@example.test`,
    });

    TestBed.tick();
  }

  it('ne récupère aucun historique sans authentification', () => {
    expect(api.getHistory).not.toHaveBeenCalled();
    expect(service.entries()).toEqual([]);
    expect(service.status()).toBe('idle');
  });

  it('récupère l’historique après connexion', () => {
    api.getHistory.mockReturnValue(of([firstEntry]));

    connect();

    expect(api.getHistory).toHaveBeenCalledTimes(1);
    expect(service.entries()).toEqual([firstEntry]);
    expect(service.count()).toBe(1);
    expect(service.status()).toBe('ready');
  });

  it('enregistre une consultation puis actualise l’historique', () => {
    connect();

    api.getHistory.mockReturnValue(of([firstEntry]));

    service.record(5);

    expect(api.record).toHaveBeenCalledWith(5);
    expect(service.entries()).toEqual([firstEntry]);
  });

  it('ignore les consultations anonymes', () => {
    service.record(5);

    expect(api.record).not.toHaveBeenCalled();
  });

  it.each([0, -1, NaN, Infinity, 1.5])('ignore un identifiant invalide : %s', (propertyId) => {
    connect();

    service.record(propertyId);

    expect(api.record).not.toHaveBeenCalled();
  });

  it('conserve l’ordre retourné par le backend', () => {
    api.getHistory.mockReturnValue(of([secondEntry, firstEntry]));

    connect();

    expect(service.entries()).toEqual([secondEntry, firstEntry]);
  });

  it('efface l’historique après confirmation du backend', () => {
    api.getHistory.mockReturnValue(of([firstEntry]));

    connect();

    service.clear();

    expect(api.clear).toHaveBeenCalledTimes(1);
    expect(service.entries()).toEqual([]);
    expect(service.count()).toBe(0);
  });

  it('conserve l’historique si sa suppression échoue', () => {
    api.getHistory.mockReturnValue(of([firstEntry]));

    api.clear.mockReturnValue(throwError(() => new Error('Network error')));

    connect();

    service.clear();

    expect(service.entries()).toEqual([firstEntry]);
    expect(service.status()).toBe('error');
  });

  it('gère une erreur de chargement', () => {
    api.getHistory.mockReturnValue(throwError(() => new Error('Network error')));

    connect();

    expect(service.status()).toBe('error');
    expect(service.entries()).toEqual([]);
  });

  it('permet de relancer le chargement', () => {
    api.getHistory.mockReturnValue(throwError(() => new Error('Network error')));

    connect();

    api.getHistory.mockReturnValue(of([firstEntry]));

    service.refresh();

    expect(service.status()).toBe('ready');
    expect(service.entries()).toEqual([firstEntry]);
  });

  it('vide immédiatement les données après déconnexion', () => {
    api.getHistory.mockReturnValue(of([firstEntry]));

    connect();

    user.set(null);

    expect(service.entries()).toEqual([]);
    expect(service.count()).toBe(0);
    expect(service.status()).toBe('idle');

    TestBed.tick();
  });

  it('isole les historiques de deux utilisateurs', () => {
    api.getHistory.mockReturnValue(of([firstEntry]));

    connect('user-1');

    expect(service.entries()).toEqual([firstEntry]);

    api.getHistory.mockReturnValue(of([secondEntry]));

    user.set({
      id: 'user-2',
      email: 'user-2@example.test',
    });

    expect(service.entries()).toEqual([]);

    TestBed.tick();

    expect(service.entries()).toEqual([secondEntry]);
  });

  it('ignore une ancienne réponse après changement de compte', () => {
    const firstRequest = new Subject<PropertyViewHistoryEntry[]>();

    api.getHistory.mockReturnValueOnce(firstRequest);

    connect('user-1');

    api.getHistory.mockReturnValue(of([secondEntry]));

    connect('user-2');

    firstRequest.next([firstEntry]);

    expect(service.entries()).toEqual([secondEntry]);
  });

  it('traite les consultations successivement', () => {
    connect();

    const firstRequest = new Subject<void>();

    api.record.mockReturnValueOnce(firstRequest).mockReturnValueOnce(of(undefined));

    service.record(5);
    service.record(8);

    expect(api.record).toHaveBeenCalledTimes(1);

    firstRequest.next(undefined);
    firstRequest.complete();

    expect(api.record).toHaveBeenCalledTimes(2);

    expect(api.record).toHaveBeenNthCalledWith(1, 5);
    expect(api.record).toHaveBeenNthCalledWith(2, 8);
  });

  it('attend la fin des consultations avant de supprimer', () => {
    connect();

    const pending = new Subject<void>();

    api.record.mockReturnValueOnce(pending);

    service.record(5);
    service.clear();

    expect(api.clear).not.toHaveBeenCalled();

    pending.next(undefined);
    pending.complete();

    expect(api.clear).toHaveBeenCalledTimes(1);
    expect(service.entries()).toEqual([]);
  });
});

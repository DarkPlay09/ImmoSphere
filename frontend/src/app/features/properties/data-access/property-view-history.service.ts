import { DOCUMENT } from '@angular/common';

import { computed, inject, Injectable, signal, untracked } from '@angular/core';

import { AuthSessionService } from '../../auth/data-access/auth-session.service';

const STORAGE_PREFIX = 'immosphere.property-history.';
const MAX_HISTORY_SIZE = 10;

export interface PropertyViewHistoryEntry {
  propertyId: number;
  viewedAt: string;
}

@Injectable({
  providedIn: 'root',
})
export class PropertyViewHistoryService {
  private readonly document = inject(DOCUMENT);
  private readonly session = inject(AuthSessionService);

  private readonly cache = signal(new Map<string, PropertyViewHistoryEntry[]>());

  private readonly storageKey = computed(() => {
    const userId = this.session.isAuthenticated() ? this.session.user()?.id : null;

    return userId ? `${STORAGE_PREFIX}${encodeURIComponent(userId)}` : null;
  });

  readonly entries = computed(() => {
    const key = this.storageKey();

    if (!key) {
      return [];
    }

    return this.cache().get(key) ?? this.read(key);
  });

  readonly count = computed(() => this.entries().length);

  record(propertyId: number): void {
    const key = this.storageKey();

    if (!key || !Number.isSafeInteger(propertyId) || propertyId <= 0) {
      return;
    }

    untracked(() => {
      const entries = [
        {
          propertyId,
          viewedAt: new Date().toISOString(),
        },
        ...this.entries().filter((entry) => entry.propertyId !== propertyId),
      ].slice(0, MAX_HISTORY_SIZE);

      this.save(key, entries);
    });
  }

  clear(): void {
    const key = this.storageKey();

    if (!key) {
      return;
    }

    this.save(key, []);
  }

  private read(key: string): PropertyViewHistoryEntry[] {
    try {
      const raw = this.document.defaultView?.localStorage.getItem(key);

      if (!raw) {
        return [];
      }

      const parsed: unknown = JSON.parse(raw);

      if (!Array.isArray(parsed)) {
        return [];
      }

      return parsed
        .filter(
          (entry): entry is PropertyViewHistoryEntry =>
            entry !== null &&
            typeof entry === 'object' &&
            Number.isSafeInteger(entry.propertyId) &&
            entry.propertyId > 0 &&
            typeof entry.viewedAt === 'string' &&
            Number.isFinite(Date.parse(entry.viewedAt)),
        )
        .slice(0, MAX_HISTORY_SIZE);
    } catch {
      return [];
    }
  }

  private save(key: string, entries: PropertyViewHistoryEntry[]): void {
    this.cache.update((current) => {
      const updated = new Map(current);

      updated.set(key, entries);

      return updated;
    });

    try {
      const storage = this.document.defaultView?.localStorage;

      if (entries.length === 0) {
        storage?.removeItem(key);
      } else {
        storage?.setItem(key, JSON.stringify(entries));
      }
    } catch {
      return;
    }
  }
}

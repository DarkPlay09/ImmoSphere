import { computed, DestroyRef, effect, inject, Injectable, signal, untracked } from '@angular/core';

import {
  catchError,
  concatMap,
  defer,
  EMPTY,
  Observable,
  of,
  Subject,
  Subscription,
  switchMap,
  tap,
} from 'rxjs';

import { AuthSessionService } from '../../auth/data-access/auth-session.service';

import {
  PropertyViewHistoryApiService,
  type PropertyViewHistoryEntry,
} from './property-view-history-api.service';

export type { PropertyViewHistoryEntry } from './property-view-history-api.service';

export type PropertyViewHistoryStatus = 'idle' | 'loading' | 'ready' | 'error';

interface HistoryState {
  userId: string | null;
  status: PropertyViewHistoryStatus;
  entries: PropertyViewHistoryEntry[];
}

type HistoryCommand =
  { type: 'refresh' } | { type: 'record'; propertyId: number } | { type: 'clear' };

interface HistoryScope {
  userId: string;
  commands: Subject<HistoryCommand>;
  subscription: Subscription;
}

const EMPTY_STATE: HistoryState = {
  userId: null,
  status: 'idle',
  entries: [],
};

@Injectable({
  providedIn: 'root',
})
export class PropertyViewHistoryService {
  private readonly session = inject(AuthSessionService);
  private readonly api = inject(PropertyViewHistoryApiService);
  private readonly destroyRef = inject(DestroyRef);

  private readonly state = signal<HistoryState>(EMPTY_STATE);

  private scope: HistoryScope | null = null;

  readonly activeUserId = computed(() =>
    this.session.isAuthenticated() ? (this.session.user()?.id ?? null) : null,
  );

  private readonly currentState = computed<HistoryState>(() => {
    const userId = this.activeUserId();
    const state = this.state();

    if (!userId) {
      return EMPTY_STATE;
    }

    if (state.userId !== userId) {
      return {
        userId,
        status: 'loading',
        entries: [],
      };
    }

    return state;
  });

  readonly entries = computed(() => this.currentState().entries);

  readonly status = computed(() => this.currentState().status);

  readonly count = computed(() => this.entries().length);

  constructor() {
    effect(() => {
      const userId = this.activeUserId();

      untracked(() => {
        if (!userId) {
          this.closeScope();
          this.state.set(EMPTY_STATE);
          return;
        }

        if (this.scope?.userId === userId) {
          return;
        }

        const scope = this.ensureScope(userId);

        scope.commands.next({ type: 'refresh' });
      });
    });

    this.destroyRef.onDestroy(() => {
      this.closeScope();
    });
  }

  refresh(): void {
    this.enqueue({ type: 'refresh' });
  }

  record(propertyId: number): void {
    if (!Number.isSafeInteger(propertyId) || propertyId <= 0) {
      return;
    }

    this.enqueue({
      type: 'record',
      propertyId,
    });
  }

  clear(): void {
    this.enqueue({ type: 'clear' });
  }

  private enqueue(command: HistoryCommand): void {
    untracked(() => {
      const userId = this.activeUserId();

      if (!userId) {
        return;
      }

      const scope = this.ensureScope(userId);

      scope.commands.next(command);
    });
  }

  private ensureScope(userId: string): HistoryScope {
    if (this.scope?.userId === userId) {
      return this.scope;
    }

    this.closeScope();

    const scope: HistoryScope = {
      userId,
      commands: new Subject<HistoryCommand>(),
      subscription: new Subscription(),
    };

    this.scope = scope;

    this.state.set({
      userId,
      status: 'loading',
      entries: [],
    });

    scope.subscription.add(
      scope.commands.pipe(concatMap((command) => this.execute(scope, command))).subscribe(),
    );

    return scope;
  }

  private execute(
    scope: HistoryScope,
    command: HistoryCommand,
  ): Observable<PropertyViewHistoryEntry[]> {
    return defer(() => {
      if (!this.isCurrent(scope)) {
        return EMPTY;
      }

      this.updateState(scope, {
        status: 'loading',
      });

      switch (command.type) {
        case 'refresh':
          return this.api.getHistory();

        case 'record':
          return this.api.record(command.propertyId).pipe(switchMap(() => this.api.getHistory()));

        case 'clear':
          return this.api.clear().pipe(switchMap(() => of<PropertyViewHistoryEntry[]>([])));
      }
    }).pipe(
      tap((entries) => {
        this.updateState(scope, {
          status: 'ready',
          entries,
        });
      }),

      catchError(() => {
        this.updateState(scope, {
          status: 'error',
        });

        return EMPTY;
      }),
    );
  }

  private updateState(scope: HistoryScope, changes: Partial<Omit<HistoryState, 'userId'>>): void {
    if (!this.isCurrent(scope)) {
      return;
    }

    this.state.update((current) => ({
      ...current,
      ...changes,
    }));
  }

  private isCurrent(scope: HistoryScope): boolean {
    return this.scope === scope && this.activeUserId() === scope.userId;
  }

  private closeScope(): void {
    const scope = this.scope;

    this.scope = null;

    scope?.subscription.unsubscribe();
    scope?.commands.complete();
  }
}

import { Injectable, computed, inject, linkedSignal, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';

import { AuthSessionService } from '../../auth/data-access/auth-session.service';

import type {
  NotaryChangeContext,
  NotaryChangeContextRequest,
  NotaryChangeContextState,
} from '../models/notary-association.model';

@Injectable()
export class NotaryChangeContextService {
  private readonly route = inject(ActivatedRoute);

  private readonly auth = inject(AuthSessionService);

  private readonly revision = signal(0);

  private readonly queryParams = toSignal(this.route.queryParamMap, {
    initialValue: this.route.snapshot.queryParamMap,
  });

  readonly active = computed(() => this.queryParams().has('changeFile'));

  readonly fileId = computed(() => this.queryParams().get('changeFile')?.trim() ?? '');

  readonly sessionStatus = this.auth.status;

  private readonly userId = computed(() => this.auth.user()?.id ?? null);

  readonly request = computed<NotaryChangeContextRequest | null>(() => {
    const fileId = this.fileId();
    const userId = this.userId();

    if (!this.active() || !fileId || !userId || !this.auth.isAuthenticated()) {
      return null;
    }

    return {
      fileId,
      userId,
      revision: this.revision(),
    };
  });

  readonly state = linkedSignal({
    source: this.request,
    computation: (): NotaryChangeContextState => ({
      status: 'idle',
    }),
  });

  readonly context = computed<NotaryChangeContext | null>(() => {
    const state = this.state();

    if (!this.request() || state.status !== 'success' || state.context.file.id !== this.fileId()) {
      return null;
    }

    return state.context;
  });

  canChoose(notaryId: string): boolean {
    if (!this.active()) {
      return true;
    }

    const context = this.context();

    return context !== null && Boolean(notaryId.trim()) && context.currentNotary.id !== notaryId;
  }

  update(request: NotaryChangeContextRequest, state: NotaryChangeContextState): void {
    if (this.request() !== request) {
      return;
    }

    if (
      state.status === 'success' &&
      (state.context.file.id !== request.fileId ||
        !state.context.currentNotary.id.trim() ||
        !state.context.currentNotary.fullName.trim())
    ) {
      this.state.set({ status: 'error' });
      return;
    }

    this.state.set(state);
  }

  retry(): void {
    if (this.auth.status() === 'error') {
      this.auth.refresh();
      return;
    }

    if (this.request()) {
      this.revision.update((value) => value + 1);
    }
  }

  markPending(): void {
    if (this.active()) {
      this.state.set({
        status: 'blocked',
        reason: 'pending',
      });
    }
  }
}

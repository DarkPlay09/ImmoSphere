import { inject, Injectable, signal } from '@angular/core';
import { CanDeactivateFn, PRIMARY_OUTLET, Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { LOCAL_DRAFT_ID, PublicationWorkspaceApi } from '../data-access/publication-workspace.api';

@Injectable({ providedIn: 'root' })
export class PublicationExit {
  readonly open = signal(false);
  readonly saving = signal(false);
  readonly failed = signal(false);
  private resolve?: (leave: boolean) => void;
  private saveDraft?: () => Promise<unknown>;
  private discardDraft?: () => void;

  confirm(save: () => Promise<unknown>, discard: () => void): Promise<boolean> {
    this.resolve?.(false);
    this.saveDraft = save;
    this.discardDraft = discard;
    this.failed.set(false);
    this.open.set(true);
    return new Promise<boolean>((resolve) => { this.resolve = resolve; });
  }

  stay(): void { this.finish(false); }

  discard(): void {
    if (this.saving()) return;
    this.discardDraft?.();
    this.finish(true);
  }

  async save(): Promise<void> {
    if (this.saving() || !this.saveDraft) return;
    this.saving.set(true);
    this.failed.set(false);
    try {
      await this.saveDraft();
      this.discardDraft?.();
      this.finish(true);
    } catch {
      this.failed.set(true);
    } finally {
      this.saving.set(false);
    }
  }

  private finish(leave: boolean): void {
    this.open.set(false);
    this.resolve?.(leave);
    this.resolve = undefined;
    this.saveDraft = undefined;
    this.discardDraft = undefined;
  }
}

export const confirmPublicationExit: CanDeactivateFn<unknown> = async (_component, route, _state, next) => {
  const router = inject(Router);
  const workspace = inject(PublicationWorkspaceApi);
  const exit = inject(PublicationExit);
  const id = Number(route.paramMap.get('id') ?? route.queryParamMap.get('draftId') ?? LOCAL_DRAFT_ID);
  const destination = router.parseUrl(next.url);
  const parts = destination.root.children[PRIMARY_OUTLET]?.segments;
  if (parts?.[0]?.path === 'publier-un-bien' &&
    Number(parts[1]?.path ?? destination.queryParams['draftId'] ?? LOCAL_DRAFT_ID) === id) return true;

  await workspace.restored;
  if (workspace.committing()) return false;
  if (!workspace.hasChanges(id)) {
    workspace.discard(id);
    return true;
  }
  return exit.confirm(() => firstValueFrom(workspace.save(id)), () => workspace.discard(id));
};

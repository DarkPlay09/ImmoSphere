import { computed, inject, Injectable, signal } from '@angular/core';
import { CanDeactivateFn, PRIMARY_OUTLET, Router, UrlTree } from '@angular/router';
import { firstValueFrom, timer } from 'rxjs';
import { LOCAL_DRAFT_ID, PublicationWorkspaceApi } from '../data-access/publication-workspace.api';
import { DRAFT_SAVED_DISPLAY_MS } from './return-after-draft-save';
import { PublicationReadinessError } from './publication-readiness';

@Injectable({ providedIn: 'root' })
export class PublicationExit {
  readonly open = signal(false);
  readonly saving = signal(false);
  readonly failed = signal(false);
  readonly saved = signal(false);
  readonly titleRequired = signal(false);
  readonly draftTitle = signal('');
  readonly canSave = computed(() => !this.titleRequired() || this.draftTitle().trim().length > 0);
  private resolve?: (leave: boolean | UrlTree) => void;
  private saveDraft?: (title?: string) => Promise<unknown>;
  private discardDraft?: () => void;
  private afterSave?: UrlTree;

  confirm(
    save: (title?: string) => Promise<unknown>,
    discard: () => void,
    afterSave?: UrlTree,
    currentTitle?: string | null,
    requireTitle = true,
  ): Promise<boolean | UrlTree> {
    this.resolve?.(false);
    this.saveDraft = save;
    this.discardDraft = discard;
    this.afterSave = afterSave;
    const title = currentTitle?.trim() ?? '';
    this.draftTitle.set(title);
    this.titleRequired.set(requireTitle && title.length === 0);
    this.failed.set(false);
    this.saved.set(false);
    this.open.set(true);
    return new Promise<boolean | UrlTree>((resolve) => { this.resolve = resolve; });
  }

  stay(): void { this.finish(false); }

  discard(): void {
    if (this.saving()) return;
    this.discardDraft?.();
    this.finish(true);
  }

  setDraftTitle(title: string): void {
    this.draftTitle.set(title);
  }

  async save(): Promise<void> {
    if (this.saving() || !this.saveDraft || !this.canSave()) return;
    this.saving.set(true);
    this.failed.set(false);
    try {
      await this.saveDraft(this.titleRequired() ? this.draftTitle().trim() : undefined);
      this.saved.set(true);
      if (this.afterSave) await firstValueFrom(timer(DRAFT_SAVED_DISPLAY_MS));
      this.discardDraft?.();
      this.finish(this.afterSave ?? true);
    } catch (error) {
      if (error instanceof PublicationReadinessError) this.finish(false);
      else this.failed.set(true);
    } finally {
      this.saving.set(false);
    }
  }

  private finish(leave: boolean | UrlTree): void {
    this.open.set(false);
    this.resolve?.(leave);
    this.resolve = undefined;
    this.saveDraft = undefined;
    this.discardDraft = undefined;
    this.afterSave = undefined;
    this.draftTitle.set('');
    this.titleRequired.set(false);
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
  const draft = await firstValueFrom(workspace.getDraft(id));
  const currentTitle = draft.titre?.trim() ?? '';
  return exit.confirm(
    (title) => {
      if (title !== undefined) workspace.stageFields(id, { titre: title });
      return firstValueFrom(workspace.save(id, draft.statutPublication));
    },
    () => workspace.discard(id),
    router.createUrlTree(['/account/properties']),
    currentTitle,
    draft.statutPublication !== 'Publiee',
  );
};

import { HttpErrorResponse } from '@angular/common/http';
import {
  afterRenderEffect,
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  ElementRef,
  inject,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import {
  EMPTY,
  expand,
  filter,
  finalize,
  Observable,
  of,
  Subscription,
  switchMap,
  take,
  timeout,
  timer,
} from 'rxjs';

import { ModalComponent } from '../../../../shared/ui/modal/modal.component';
import { isPremiumRequiredError } from '../../data-access/advertisement-quota';
import type {
  PhotoEditAction,
  PhotoEditRequest,
  PhotoEditRoom,
  PhotoEditStatus,
  PhotoEditStyle,
} from '../../data-access/property-photo-edit.model';
import {
  PropertyDraftPhoto,
  PublishPropertyApiService,
} from '../../data-access/publish-property-api.service';

@Component({
  selector: 'app-property-photo-editor',
  standalone: true,
  imports: [FormsModule, ModalComponent, TranslatePipe],
  templateUrl: './photo-editor.component.html',
  styleUrl: './photo-editor.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PhotoEditorComponent {
  private readonly api = inject(PublishPropertyApiService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly comparison = viewChild<ElementRef<HTMLElement>>('comparison');
  private expiryTimer?: Subscription;

  readonly bienId = input.required<number>();
  readonly photo = input.required<PropertyDraftPhoto>();
  readonly originalUrl = input.required<string>();
  readonly closed = output<void>();
  readonly accepted = output<PropertyDraftPhoto>();

  readonly labels = 'publishProperty.photoEditor.';
  readonly actions: readonly { id: PhotoEditAction; icon: string }[] = [
    { id: 'amenager', icon: 'chair' },
    { id: 'supprimer', icon: 'ink_eraser' },
    { id: 'remplacer', icon: 'swap_horiz' },
    { id: 'recolorer', icon: 'palette' },
    { id: 'renover', icon: 'format_paint' },
    { id: 'ameliorer', icon: 'light_mode' },
  ];
  readonly rooms: readonly PhotoEditRoom[] = [
    'salon',
    'cuisine',
    'chambre',
    'salle-de-bain',
    'bureau',
  ];
  readonly styles: readonly { id: PhotoEditStyle; image: string }[] = [
    { id: 'moderne', image: '/images/photo-editor/styles/moderne.jpg' },
    { id: 'scandinave', image: '/images/photo-editor/styles/scandinave.jpg' },
    { id: 'industriel', image: '/images/photo-editor/styles/industriel.jpg' },
    { id: 'minimaliste', image: '/images/photo-editor/styles/minimaliste.jpg' },
    { id: 'classique', image: '/images/photo-editor/styles/classique.jpg' },
    { id: 'contemporain', image: '/images/photo-editor/styles/contemporain.jpg' },
  ];

  readonly mode = signal<'guide' | 'avance'>('guide');
  readonly action = signal<PhotoEditAction>('renover');
  readonly room = signal<PhotoEditRoom>('salon');
  readonly style = signal<PhotoEditStyle>('scandinave');
  readonly prompt = signal('');
  readonly target = signal('');
  readonly replacement = signal('');
  readonly color = signal('');
  readonly instructions = signal('');
  readonly usesRoom = computed(() => this.action() === 'amenager' || this.action() === 'renover');
  readonly usesTarget = computed(() =>
    ['supprimer', 'remplacer', 'recolorer'].includes(this.action()),
  );

  readonly generating = signal(false);
  readonly saving = signal(false);
  readonly busy = computed(() => this.generating() || this.saving());
  readonly error = signal<string | null>(null);
  readonly previewUrl = signal<string | null>(null);
  readonly expired = signal(false);
  readonly comparisonView = signal<'original' | 'preview'>('preview');
  private readonly task = signal<PhotoEditStatus | null>(null);
  readonly canResume = computed(() => {
    const task = this.task();
    return (
      !!this.error() &&
      !!task &&
      !this.expired() &&
      (this.isPending(task) || task.statut === 'Terminee')
    );
  });

  readonly request = computed<PhotoEditRequest | null>(() => {
    if (this.mode() === 'avance') {
      const prompt = this.prompt().trim();
      return prompt && prompt.length <= 400 ? { mode: 'avance', prompt } : null;
    }

    const instructions = this.instructions().trim();
    const cible = this.target().trim();
    const remplacement = this.replacement().trim();
    const couleur = this.color().trim();
    if (instructions.length > 400) return null;

    const common = {
      mode: 'guide' as const,
      instructionsSupplementaires: instructions || undefined,
    };
    const action = this.action();
    switch (action) {
      case 'amenager':
      case 'renover':
        return { ...common, action, typePiece: this.room(), style: this.style() };
      case 'supprimer':
        return cible && cible.length <= 120 ? { ...common, action, cible } : null;
      case 'remplacer':
        return cible && cible.length <= 120 && remplacement && remplacement.length <= 160
          ? { ...common, action, cible, remplacement }
          : null;
      case 'recolorer':
        return cible && cible.length <= 120 && couleur && couleur.length <= 80
          ? { ...common, action, cible, couleur }
          : null;
      case 'ameliorer':
        return { ...common, action };
    }
  });

  constructor() {
    afterRenderEffect(() => this.comparison()?.nativeElement.focus({ preventScroll: true }));
    this.destroyRef.onDestroy(() => {
      this.expiryTimer?.unsubscribe();
      const url = this.previewUrl();
      if (url) URL.revokeObjectURL(url);
    });
  }

  generate(): void {
    const request = this.request();
    if (!request || this.busy()) return;

    this.adjust();
    this.loadPreview(this.api.startPhotoEdit(this.bienId(), this.photo().id, request));
  }

  resume(): void {
    const task = this.task();
    if (task && this.canResume() && !this.busy()) {
      this.loadPreview(of(task));
    }
  }

  adjust(): void {
    const url = this.previewUrl();
    if (url) URL.revokeObjectURL(url);
    this.expiryTimer?.unsubscribe();
    this.previewUrl.set(null);
    this.task.set(null);
    this.error.set(null);
    this.expired.set(false);
  }

  accept(): void {
    const task = this.task();
    if (!task || !this.previewUrl() || this.expired() || this.busy()) return;

    this.saving.set(true);
    this.error.set(null);
    const acceptance = task.localPreview
      ? this.api.acceptPhotoEdit(this.bienId(), this.photo().id, task.id, task.localPreview)
      : this.api.acceptPhotoEdit(this.bienId(), this.photo().id, task.id);
    acceptance
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.saving.set(false)),
      )
      .subscribe({
        next: (photo) => this.accepted.emit(photo),
        error: (error: unknown) => this.reportError(error, 'saveError'),
      });
  }

  close(): void {
    if (!this.saving()) this.closed.emit();
  }

  private loadPreview(initial: Observable<PhotoEditStatus>): void {
    this.generating.set(true);
    this.error.set(null);
    initial
      .pipe(
        switchMap((task) =>
          of(task).pipe(
            expand((status) => {
              this.task.set(status);
              return this.isPending(status)
                ? timer(1800).pipe(
                    switchMap(() =>
                      this.api.getPhotoEdit(this.bienId(), this.photo().id, status.id),
                    ),
                  )
                : EMPTY;
            }),
            filter((status) => !this.isPending(status)),
            take(1),
            timeout({ first: 180_000 }),
          ),
        ),
        switchMap((status) => {
          this.task.set(status);
          if (status.localPreview) return of(status.localPreview);
          if (status.statut !== 'Terminee' || !status.apercuUrl) {
            throw new Error('Photo edit failed.');
          }
          return this.api.getPhotoEditPreview(this.bienId(), this.photo().id, status.id);
        }),
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.generating.set(false)),
      )
      .subscribe({
        next: (blob) => {
          this.comparisonView.set('preview');
          this.previewUrl.set(URL.createObjectURL(blob));
          const expiry = this.task()?.apercuExpireLeUtc;
          if (expiry) {
            this.expiryTimer = timer(Math.max(0, Date.parse(expiry) - Date.now()))
              .pipe(takeUntilDestroyed(this.destroyRef))
              .subscribe(() => {
                this.expired.set(true);
                this.error.set('expired');
              });
          }
        },
        error: (error: unknown) => this.reportError(error, 'generationError'),
      });
  }

  private isPending(status: PhotoEditStatus): boolean {
    return status.statut === 'EnAttente' || status.statut === 'EnCours';
  }

  private reportError(error: unknown, fallback: string): void {
    if (isPremiumRequiredError(error)) {
      this.error.set('premiumRequired');
    } else if (error instanceof HttpErrorResponse && error.status === 410) {
      this.expired.set(true);
      this.error.set('expired');
    } else if (error instanceof HttpErrorResponse && error.status === 429) {
      this.error.set('rateLimit');
    } else {
      this.error.set(fallback);
    }
  }
}

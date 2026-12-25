import { LOCAL_DRAFT_ID, PublicationWorkspaceApi } from '../../data-access/publication-workspace.api';
import { PublicationSaveValidationComponent } from '../../components/publication-save-validation.component';
import { PublicationReadinessError } from '../../utils/publication-readiness';
import { returnAfterDraftSave } from '../../utils/return-after-draft-save';
import { DOCUMENT } from '@angular/common';
import {
  navigateToPublicationStep,
  PUBLICATION_STEPS,
  PublicationStep,
} from '../../utils/publication-steps';
import {
  afterNextRender,
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  Injector,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { catchError, concatMap, finalize, forkJoin, from, of, switchMap, toArray } from 'rxjs';

import { AccountSubscriptionStatus } from '../../../agency-management/models/agency-subscription.model';
import { PersonalSubscriptionService } from '../../../profile/data-access/personal-subscription.service';
import { resolveApiImageUrl } from '../../../../shared/properties/mappers/property-search.mapper';
import {
  PremiumFeatureLockComponent,
  resolvePremiumLockRole,
} from '../../../../shared/subscription/components/premium-feature-lock/premium-feature-lock.component';
import { PhotoEditorComponent } from '../../components/photo-editor/photo-editor.component';
import { PropertyVirtualTourComponent } from '../../../../shared/properties/components/property-virtual-tour/property-virtual-tour.component';
import {
  PropertyDraftDetail,
  PropertyDraftPhoto,
  PropertyDraftTour,
  PublishPropertyApiService,
  UpdatePropertyDraftRequest,
} from '../../data-access/publish-property-api.service';

const MAX_PHOTOS = 20;
const MAX_PHOTO_SIZE = 10 * 1024 * 1024;
const MAX_TOUR_SIZE = 30 * 1024 * 1024;
const ACCEPTED_IMAGE_TYPES = ['image/jpeg', 'image/png', 'image/webp'];

@Component({
  selector: 'app-publish-property-presentation',
  standalone: true,
  imports: [
    PublicationSaveValidationComponent,
    ReactiveFormsModule,
    TranslatePipe,
    PhotoEditorComponent,
    PremiumFeatureLockComponent,
    PropertyVirtualTourComponent,
  ],
  templateUrl: './presentation.component.html',
  styleUrl: './presentation.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PresentationComponent implements OnInit {
  private readonly formBuilder = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly publishApi = inject(PublishPropertyApiService);
  private readonly workspace = this.publishApi instanceof PublicationWorkspaceApi ? this.publishApi : null;
  private readonly destroyRef = inject(DestroyRef);
  private readonly injector = inject(Injector);
  private readonly document = inject(DOCUMENT);
  private readonly subscriptionStatusApi = inject(PersonalSubscriptionService, { optional: true });

  readonly steps = PUBLICATION_STEPS;

  goToStep(step: PublicationStep): void {
    if (this.draftId !== null) navigateToPublicationStep(this.router, this.draftId, step);
  }
  readonly maxPhotos = MAX_PHOTOS;
  readonly photos = signal<PropertyDraftPhoto[]>([]);
  readonly regularPhotoCount = computed(
    () => this.photos().filter((photo) => !photo.estRetoucheeParIa).length,
  );
  readonly tours = signal<PropertyDraftTour[]>([]);
  readonly tourViews = computed(() =>
    this.tours().map((tour) => ({
      libelle: tour.libelle,
      url: this.tourUrl(tour),
      ordre: tour.ordre,
      texteAlternatif: tour.texteAlternatif,
    })),
  );
  readonly loading = signal(true);
  readonly loadError = signal(false);
  readonly saving = signal(false);
  readonly saveSucceeded = signal(false);
  readonly submitError = signal(false);
  readonly uploadingPhotos = signal(false);
  readonly uploadingTour = signal(false);
  readonly mediaErrorKey = signal<string | null>(null);
  readonly deletingMediaId = signal<number | null>(null);
  readonly renamingTourIds = signal<ReadonlySet<number>>(new Set<number>());
  readonly renamingTourOrders = computed(() => new Set(
    this.tours().filter((tour) => this.renamingTourIds().has(tour.id)).map((tour) => tour.ordre),
  ));
  readonly draggedPhotoId = signal<number | null>(null);
  readonly editingPhotoId = signal<number | null>(null);
  readonly editedPhotoLabel = signal('');

  private readonly draft = signal<PropertyDraftDetail | null>(null);
  protected readonly saveLabelKey = computed(() => this.draft()?.statutPublication === 'Publiee'
    ? 'publishProperty.actions.savePublished'
    : 'publishProperty.actions.save');
  private draftId: number | null = null;
  readonly canEditPhotos = computed(() => this.draft()?.statutPublication === 'Brouillon');
  protected readonly canRetouchPhotos = computed(() => {
    const status = this.draft()?.statutPublication;
    return status === 'Brouillon' || status === 'Publiee';
  });
  /** Vrai si le compte dispose d'un abonnement Premium actif autorisant la retouche IA (A4). */
  readonly aiPhotoEditingAllowed = signal(false);
  private readonly subscriptionStatus = signal<AccountSubscriptionStatus | null>(null);
  readonly lockRole = computed(() => resolvePremiumLockRole(this.subscriptionStatus()));
  readonly photoEditor = signal<{
    bienId: number;
    photo: PropertyDraftPhoto;
    trigger: HTMLButtonElement;
  } | null>(null);

  readonly form = this.formBuilder.nonNullable.group({
    titre: ['', Validators.maxLength(150)],
    description: ['', Validators.maxLength(5000)],
  });

  ngOnInit(): void {
    window.scrollTo({
      top: 0,
      left: 0,
      behavior: 'instant',
    });
    this.form.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
      if (this.workspace && this.form.dirty && this.draftId !== null) {
        this.workspace.stageFields(this.draftId, this.form.getRawValue());
      }
    });
    this.loadPresentation();
  }

  loadPresentation(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));
    if (!Number.isInteger(id) || (id <= 0 && !(this.workspace && id === LOCAL_DRAFT_ID))) {
      this.loading.set(false);
      this.loadError.set(true);
      return;
    }

    this.draftId = id;
    this.loading.set(true);
    this.loadError.set(false);

    this.loadSubscriptionStatus();

    forkJoin({
      draft: this.publishApi.getDraft(id),
      photos: this.publishApi.getPhotos(id),
      tours: this.publishApi.getTours(id),
    })
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.loading.set(false)),
      )
      .subscribe({
        next: ({ draft, photos, tours }) => {
          this.draft.set(draft);
          this.photos.set(this.sortByOrder(photos));
          this.tours.set(this.sortByOrder(tours));
          this.form.patchValue({
            titre: draft.titre ?? '',
            description: draft.description ?? '',
          });
        },
        error: () => this.loadError.set(true),
      });
  }

  private loadSubscriptionStatus(): void {
    if (!this.subscriptionStatusApi) {
      return;
    }
    this.subscriptionStatusApi
      .getAccountStatus()
      .pipe(
        catchError(() => of(null)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((status) => {
        if (status !== null) {
          this.subscriptionStatus.set(status);
          this.aiPhotoEditingAllowed.set(status.isPremium && status.features.aiImageEditing);
        }
      });
  }

  photoUrl(photo: PropertyDraftPhoto): string {
    if (photo.chemin.startsWith('blob:')) return photo.chemin;
    return resolveApiImageUrl(photo.chemin) ?? '';
  }

  openPhotoEditor(photo: PropertyDraftPhoto, trigger: HTMLButtonElement): void {
    if (this.draftId === null || !this.canRetouchPhotos() || !this.aiPhotoEditingAllowed()) {
      return;
    }
    this.photoEditor.set({ bienId: this.draftId, photo, trigger });
  }

  closePhotoEditor(): void {
    const editor = this.photoEditor();
    this.photoEditor.set(null);
    if (editor) {
      afterNextRender(() => editor.trigger.focus(), { injector: this.injector });
    }
  }

  onPhotoEditAccepted(photo: PropertyDraftPhoto): void {
    this.photos.update((photos) => {
      const ordered = photos.filter(({ id }) => id !== photo.id);
      ordered.splice(photo.ordre, 0, photo);
      return ordered.map((item, ordre) => ({ ...item, ordre }));
    });
    this.closePhotoEditor();
  }

  tourUrl(tour: PropertyDraftTour): string {
    if (tour.url.startsWith('blob:')) return tour.url;
    return resolveApiImageUrl(tour.url) ?? '';
  }

  hasError(controlName: 'titre' | 'description', error: string): boolean {
    const control = this.form.controls[controlName];
    return control.touched && control.hasError(error);
  }

  onPhotoInput(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.uploadPhotos(Array.from(input.files ?? []));
    input.value = '';
  }

  onPhotoDrop(event: DragEvent): void {
    event.preventDefault();
    this.uploadPhotos(Array.from(event.dataTransfer?.files ?? []));
  }

  uploadPhotos(files: File[]): void {
    const id = this.draftId;
    if (id === null || files.length === 0 || this.uploadingPhotos()) return;

    this.mediaErrorKey.set(null);
    const remainingSlots = MAX_PHOTOS - this.regularPhotoCount();
    if (files.length > remainingSlots) {
      this.mediaErrorKey.set('publishProperty.presentationStep.errors.photoLimit');
      return;
    }
    if (files.some((file) => !this.isAcceptedImage(file))) {
      this.mediaErrorKey.set('publishProperty.presentationStep.errors.photoFormat');
      return;
    }
    if (files.some((file) => file.size > MAX_PHOTO_SIZE)) {
      this.mediaErrorKey.set('publishProperty.presentationStep.errors.photoSize');
      return;
    }

    this.uploadingPhotos.set(true);
    from(files)
      .pipe(
        concatMap((file) => this.publishApi.uploadPhoto(id, file, this.labelFromFile(file))),
        toArray(),
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.uploadingPhotos.set(false)),
      )
      .subscribe({
        next: (uploaded) => this.photos.set(this.sortByOrder([...this.photos(), ...uploaded])),
        error: () => this.mediaErrorKey.set('publishProperty.presentationStep.errors.upload'),
      });
  }

  setMainPhoto(photo: PropertyDraftPhoto): void {
    const id = this.draftId;
    if (id === null || photo.ordre === 0) return;

    this.publishApi
      .setMainPhoto(id, photo.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          const reordered = [photo, ...this.photos().filter((item) => item.id !== photo.id)].map(
            (item, index) => ({ ...item, ordre: index }),
          );
          this.photos.set(reordered);
        },
        error: () => this.mediaErrorKey.set('publishProperty.presentationStep.errors.mediaAction'),
      });
  }

  deletePhoto(photoId: number): void {
    const id = this.draftId;
    if (id === null || this.deletingMediaId() !== null) return;

    this.deletingMediaId.set(photoId);
    this.publishApi
      .deletePhoto(id, photoId)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.deletingMediaId.set(null)),
      )
      .subscribe({
        next: () => this.photos.set(this.photos().filter((photo) => photo.id !== photoId)),
        error: () => this.mediaErrorKey.set('publishProperty.presentationStep.errors.mediaAction'),
      });
  }

  startPhotoRename(photo: PropertyDraftPhoto): void {
    if (!this.canEditPhotos()) return;
    this.editingPhotoId.set(photo.id);
    this.editedPhotoLabel.set(photo.texteAlternatif);
    afterNextRender(() => {
      const input = this.document.getElementById(`photo-label-${photo.id}`) as HTMLInputElement | null;
      input?.focus();
      input?.select();
    }, { injector: this.injector });
  }

  updateEditedPhotoLabel(label: string): void {
    this.editedPhotoLabel.set(label);
  }

  cancelPhotoRename(): void {
    this.editingPhotoId.set(null);
    this.editedPhotoLabel.set('');
  }

  savePhotoLabel(photo: PropertyDraftPhoto): void {
    const id = this.draftId;
    if (id === null || this.editingPhotoId() !== photo.id) return;

    const label = this.editedPhotoLabel().trim();
    if (!label || label === photo.texteAlternatif) {
      this.cancelPhotoRename();
      return;
    }

    const previous = this.photos();
    this.photos.update((photos) => photos.map((item) =>
      item.id === photo.id ? { ...item, texteAlternatif: label } : item));
    this.cancelPhotoRename();
    this.publishApi.renamePhoto(id, photo.id, label)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        error: () => {
          this.photos.set(previous);
          this.mediaErrorKey.set('publishProperty.presentationStep.errors.mediaAction');
        },
      });
  }

  startPhotoDrag(photoId: number): void {
    this.draggedPhotoId.set(photoId);
  }

  dropPhoto(targetId: number): void {
    const id = this.draftId;
    const draggedId = this.draggedPhotoId();
    this.draggedPhotoId.set(null);
    if (id === null || draggedId === null || draggedId === targetId) return;

    const reordered = [...this.photos()];
    const fromIndex = reordered.findIndex((photo) => photo.id === draggedId);
    const targetIndex = reordered.findIndex((photo) => photo.id === targetId);
    if (fromIndex < 0 || targetIndex < 0) return;

    const [moved] = reordered.splice(fromIndex, 1);
    reordered.splice(targetIndex, 0, moved);
    const normalized = reordered.map((photo, index) => ({ ...photo, ordre: index }));
    const previous = this.photos();
    this.photos.set(normalized);

    this.publishApi
      .reorderPhotos(
        id,
        normalized.map((photo) => photo.id),
      )
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        error: () => {
          this.photos.set(previous);
          this.mediaErrorKey.set('publishProperty.presentationStep.errors.mediaAction');
        },
      });
  }

  onTourInput(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0] ?? null;
    input.value = '';
    if (file !== null) this.uploadTour(file);
  }

  uploadTour(file: File): void {
    const id = this.draftId;
    if (id === null || this.uploadingTour()) return;

    this.mediaErrorKey.set(null);
    if (!this.isAcceptedImage(file)) {
      this.mediaErrorKey.set('publishProperty.presentationStep.errors.tourFormat');
      return;
    }
    if (file.size > MAX_TOUR_SIZE) {
      this.mediaErrorKey.set('publishProperty.presentationStep.errors.tourSize');
      return;
    }

    this.uploadingTour.set(true);
    const label = this.labelFromFile(file).slice(0, 100);
    this.publishApi
      .uploadTour(id, file, label, label)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.uploadingTour.set(false)),
      )
      .subscribe({
        next: (tour) => this.tours.set(this.sortByOrder([...this.tours(), tour])),
        error: () => this.mediaErrorKey.set('publishProperty.presentationStep.errors.upload'),
      });
  }

  deleteTour(tourId: number): void {
    const id = this.draftId;
    if (id === null || this.deletingMediaId() !== null) return;

    this.deletingMediaId.set(tourId);
    this.publishApi
      .deleteTour(id, tourId)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.deletingMediaId.set(null)),
      )
      .subscribe({
        next: () => this.tours.set(this.tours().filter((tour) => tour.id !== tourId)),
        error: () => this.mediaErrorKey.set('publishProperty.presentationStep.errors.mediaAction'),
      });
  }

  renameTour(change: { ordre: number; libelle: string }): void {
    const id = this.draftId;
    const tour = this.tours().find((item) => item.ordre === change.ordre);
    const libelle = change.libelle.trim();
    if (id === null || !tour || !libelle || libelle === tour.libelle) return;

    this.mediaErrorKey.set(null);
    this.tours.update((tours) => tours.map((item) =>
      item.id === tour.id ? { ...item, libelle, texteAlternatif: libelle } : item));
    this.renamingTourIds.update((ids) => new Set(ids).add(tour.id));
    this.publishApi.renameTour(id, tour.id, libelle)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.renamingTourIds.update((ids) => {
          const updated = new Set(ids);
          updated.delete(tour.id);
          return updated;
        })),
      )
      .subscribe({
        error: () => {
          this.tours.update((tours) => tours.map((item) => item.id === tour.id ? tour : item));
          this.mediaErrorKey.set('publishProperty.presentationStep.errors.mediaAction');
        },
      });
  }

  backToCharacteristics(): void {
    if (this.draftId !== null) {
      void this.router.navigate(['/publier-un-bien', this.draftId, 'caracteristiques']);
    }
  }

  saveDraft(continueAfterSave = false): void {
    const draft = this.draft();
    const id = this.draftId;
    this.form.markAllAsTouched();
    if (draft === null || id === null || this.form.invalid || this.saving()) return;

    const values = this.form.getRawValue();
    const {
      id: _id,
      statutPublication: _statutPublication,
      cheminPeb: _cheminPeb,
      ...persistedValues
    } = draft;
    const request: UpdatePropertyDraftRequest = {
      ...persistedValues,
      titre: values.titre.trim(),
      description: values.description.trim(),
    };

    this.saving.set(true);
    this.saveSucceeded.set(false);
    this.submitError.set(false);
    this.publishApi
      .updateDraft(id, request)
      .pipe(
        switchMap(() => this.workspace && !continueAfterSave
          ? this.workspace.save(id, draft.statutPublication)
          : of(id)),
        returnAfterDraftSave(this.router, !continueAfterSave),
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.saving.set(false)),
      )
      .subscribe({
        next: () => {
          this.draft.set({ ...draft, ...request });
          this.saveSucceeded.set(true);
          this.form.markAsPristine();
          if (continueAfterSave) {
            void this.router.navigate(['/publier-un-bien', id, 'publication']);
          }
        },
        error: (error: unknown) => {
          if (!(error instanceof PublicationReadinessError)) this.submitError.set(true);
        },
      });
  }

  private isAcceptedImage(file: File): boolean {
    return ACCEPTED_IMAGE_TYPES.includes(file.type);
  }

  private labelFromFile(file: File): string {
    return (
      file.name
        .replace(/\.[^.]+$/, '')
        .replace(/[-_]+/g, ' ')
        .trim() || 'Vue du bien'
    );
  }

  private sortByOrder<T extends { ordre: number }>(items: T[]): T[] {
    return [...items].sort((a, b) => a.ordre - b.ordre);
  }
}

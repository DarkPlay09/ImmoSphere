import { HttpErrorResponse } from '@angular/common/http';
import { LOCAL_DRAFT_ID, PublicationWorkspaceApi } from '../../data-access/publication-workspace.api';
import {
  navigateToPublicationStep,
  PUBLICATION_STEPS,
  PublicationStep,
} from '../../utils/publication-steps';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { EMPTY, finalize, forkJoin, of, switchMap, tap } from 'rxjs';

import {
  AuthApiService,
  type UpdateProfileRequest,
} from '../../../auth/data-access/auth-api.service';
import { AuthSessionService } from '../../../auth/data-access/auth-session.service';
import {
  PropertyDraftCompleteness,
  PropertyDraftDetail,
  PublishPropertyApiService,
  UpdatePropertyDraftRequest,
} from '../../data-access/publish-property-api.service';
import {
  advertisementQuotaInfo,
  quotaFeedbackForRole,
} from '../../data-access/advertisement-quota';

@Component({
  selector: 'app-publish-property-publication',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, TranslatePipe],
  templateUrl: './publication.component.html',
  styleUrl: './publication.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PublicationComponent implements OnInit {
  private readonly formBuilder = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly publishApi = inject(PublishPropertyApiService);
  private readonly workspace = this.publishApi instanceof PublicationWorkspaceApi ? this.publishApi : null;
  private readonly authApi = inject(AuthApiService);
  private readonly destroyRef = inject(DestroyRef);

  readonly session = inject(AuthSessionService);
  readonly steps = PUBLICATION_STEPS;

  goToStep(step: PublicationStep): void {
    if (this.draftId !== null) navigateToPublicationStep(this.router, this.draftId, step);
  }
  readonly loading = signal(true);
  readonly loadError = signal(false);
  readonly saving = signal(false);
  readonly publishing = signal(false);
  readonly saveSucceeded = signal(false);
  readonly submitError = signal(false);
  readonly publicationError = signal(false);
  /** Limite atteinte à la publication (A2) ; `null` sinon. */
  readonly quotaLimit = signal<number | null>(null);
  readonly quotaCurrent = signal<number | null>(null);
  readonly quotaGuidance = computed(() => quotaFeedbackForRole(this.session.user()?.role));
  readonly published = signal(false);
  readonly completeness = signal<PropertyDraftCompleteness | null>(null);

  private readonly draft = signal<PropertyDraftDetail | null>(null);
  private draftId: number | null = null;

  readonly editingExistingListing = computed(() => {
    const draft = this.draft();
    return draft !== null && draft.statutPublication !== 'Brouillon';
  });

  readonly form = this.formBuilder.nonNullable.group({
    prix: [0, [Validators.required, Validators.min(1)]],
    phoneNumber: ['', [Validators.pattern(/^\+?(?:[\s().-]*\d){7,15}[\s().-]*$/)]],
  });

  ngOnInit(): void {
    this.form.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
      if (this.workspace && this.form.dirty && this.draftId !== null) {
        this.workspace.stageFields(this.draftId, { prix: this.form.controls.prix.value });
        if (this.form.controls.phoneNumber.dirty) {
          this.workspace.stagePhone(this.draftId, this.form.controls.phoneNumber.value);
        }
      }
    });
    this.loadPublication();
  }

  loadPublication(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));
    if (!Number.isInteger(id) || (id <= 0 && !(this.workspace && id === LOCAL_DRAFT_ID))) {
      this.loading.set(false);
      this.loadError.set(true);
      return;
    }

    this.draftId = id;
    this.loading.set(true);
    this.loadError.set(false);

    forkJoin({
      draft: this.publishApi.getDraft(id),
      completeness: this.publishApi.getCompleteness(id),
    })
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.loading.set(false)),
      )
      .subscribe({
        next: ({ draft, completeness }) => {
          this.draft.set(draft);
          this.completeness.set(completeness);
          this.form.patchValue({
            prix: draft.prix ?? 0,
            phoneNumber: this.workspace?.stagedPhone(id) ?? this.session.user()?.phoneNumber ?? '',
          });
        },
        error: () => this.loadError.set(true),
      });
  }

  saveDraft(): void {
    this.persist(false);
  }

  publish(): void {
    this.persist(true);
  }

  backToPresentation(): void {
    if (this.draftId !== null) {
      void this.router.navigate(['/publier-un-bien', this.draftId, 'presentation']);
    }
  }

  hasPriceError(): boolean {
    const control = this.form.controls.prix;
    return control.touched && control.invalid;
  }

  hasPhoneError(error: 'required' | 'pattern'): boolean {
    const control = this.form.controls.phoneNumber;
    return control.touched && control.hasError(error);
  }

  missingFieldLabelKey(field: string): string {
    return `publishProperty.publicationStep.readiness.fields.${field}`;
  }

  missingFieldStepKey(field: string): string {
    if (field === 'typeBien' || field === 'typeTransaction') {
      return 'publishProperty.progress.property';
    }
    if (field.startsWith('adresse.')) return 'publishProperty.progress.location';
    if (field === 'surface') return 'publishProperty.progress.features';
    if (field === 'titre' || field === 'description' || field === 'photos') {
      return 'publishProperty.progress.presentation';
    }
    return 'publishProperty.progress.price';
  }

  private persist(publishAfterSave: boolean): void {
    const draft = this.draft();
    const id = this.draftId;
    const shouldPublish = publishAfterSave && draft?.statutPublication === 'Brouillon';
    this.form.markAllAsTouched();
    const phoneNumber = this.form.controls.phoneNumber.value.trim();
    if (shouldPublish && !phoneNumber) {
      this.form.controls.phoneNumber.setErrors({ required: true });
    }
    if (draft === null || id === null || this.form.invalid || this.saving() || this.publishing()) {
      return;
    }

    const user = this.session.user();
    if (user === null) {
      this.submitError.set(true);
      return;
    }

    const {
      id: _id,
      statutPublication: _statutPublication,
      cheminPeb: _cheminPeb,
      ...persistedValues
    } = draft;
    const request: UpdatePropertyDraftRequest = {
      ...persistedValues,
      prix: this.form.controls.prix.value,
    };
    const profileRequest: UpdateProfileRequest = {
      givenName: user.givenName?.trim() ?? '',
      name: user.name?.trim() ?? '',
      email: user.email.trim(),
      phoneNumber: phoneNumber || null,
    };

    const activity = publishAfterSave ? this.publishing : this.saving;
    activity.set(true);
    this.saveSucceeded.set(false);
    this.submitError.set(false);
    this.publicationError.set(false);
    this.quotaLimit.set(null);
    this.quotaCurrent.set(null);

    this.publishApi
      .updateDraft(id, request)
      .pipe(
        tap(() => this.draft.set({ ...draft, ...request })),
        switchMap(() => {
          if (this.workspace) {
            this.workspace.stagePhone(id, phoneNumber);
            return this.workspace.save(id);
          }
          return this.authApi.updateProfile(profileRequest).pipe(tap((updatedUser) => this.session.updateCurrentUser(updatedUser)));
        }),
        switchMap(() => this.publishApi.getCompleteness(id)),
        tap((completeness) => this.completeness.set(completeness)),
        switchMap((completeness) => {
          if (!publishAfterSave) {
            this.saveSucceeded.set(true);
            this.form.markAsPristine();
            return EMPTY;
          }
          if (draft.statutPublication !== 'Brouillon') {
            return of({ statutPublication: draft.statutPublication });
          }
          if (!completeness.estComplet) {
            this.publicationError.set(true);
            return EMPTY;
          }
          return this.publishApi.publish(id);
        }),
        takeUntilDestroyed(this.destroyRef),
        finalize(() => activity.set(false)),
      )
      .subscribe({
        next: (result) => {
          this.published.set(result.statutPublication === 'Publiee');
          void this.router.navigate(
            result.statutPublication === 'Publiee' ? ['/properties', this.workspace?.serverId(id) ?? id] : ['/account/properties'],
          );
        },
        error: (error: HttpErrorResponse) => {
          const missing = error.error?.champsManquants;
          const quota = advertisementQuotaInfo(error);
          if (quota !== null) {
            this.quotaLimit.set(quota.limit);
            this.quotaCurrent.set(quota.current);
          } else if (Array.isArray(missing)) {
            this.completeness.set({ estComplet: false, champsManquants: missing });
            this.publicationError.set(true);
          } else if (publishAfterSave) {
            this.publicationError.set(true);
          } else {
            this.submitError.set(true);
          }
        },
      });
  }
}

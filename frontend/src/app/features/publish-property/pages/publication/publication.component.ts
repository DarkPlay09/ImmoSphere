import { HttpErrorResponse } from '@angular/common/http';
import { PublicationSaveValidationComponent } from '../../components/publication-save-validation.component';
import {
  missingFieldLabelKey,
  missingFieldStepKey,
  PUBLICATION_PHONE_PATTERN,
  PublicationReadinessError,
} from '../../utils/publication-readiness';
import { PropertyDeleteComponent } from '../../../properties/components/property-delete/property-delete.component';
import { LOCAL_DRAFT_ID, PublicationWorkspaceApi } from '../../data-access/publication-workspace.api';
import { returnAfterDraftSave } from '../../utils/return-after-draft-save';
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
import { EMPTY, finalize, forkJoin, type Observable, of, switchMap, tap } from 'rxjs';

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
  imports: [ReactiveFormsModule, RouterLink, TranslatePipe, PropertyDeleteComponent, PublicationSaveValidationComponent],
  templateUrl: './publication.component.html',
  styleUrl: './publication.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PublicationComponent implements OnInit {
  private readonly formBuilder = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly publishApi = inject(PublishPropertyApiService);
  private readonly workspace =
    this.publishApi instanceof PublicationWorkspaceApi ? this.publishApi : null;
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

  protected readonly draft = signal<PropertyDraftDetail | null>(null);
  protected readonly saveLabelKey = computed(() => this.draft()?.statutPublication === 'Publiee'
    ? 'publishProperty.actions.savePublished'
    : 'publishProperty.actions.save');
  private draftId: number | null = null;

  protected savedDraftId(): number | null {
    const id = this.draftId;
    if (id === null || this.draft()?.statutPublication !== 'Brouillon') return null;

    const serverId = this.workspace?.serverId(id) ?? id;
    return serverId > 0 ? serverId : null;
  }

  protected onDraftDeleted(): void {
    if (this.draftId !== null) this.workspace?.discard(this.draftId);
    this.draft.set(null);
    void this.router.navigate(['/account/properties'], { info: 'draft-deleted' });
  }

  readonly editingExistingListing = computed(() => {
    const draft = this.draft();
    return draft !== null && draft.statutPublication !== 'Brouillon';
  });

  readonly isListingOwner = computed(() => this.draft()?.estProprietaire !== false);

  /** Vrai lors de la modification d'une annonce existante (publiée, retirée ou appartenant à un autre agent). */
  readonly isEditingExisting = computed(
    () => this.editingExistingListing() || !this.isListingOwner(),
  );

  contactName(): string {
    const draft = this.draft();
    if (draft?.estProprietaire === false) {
      return draft.annonceurNom?.trim() ?? '';
    }
    return draft?.annonceurNom?.trim() || this.session.displayName() || '';
  }

  contactEmail(): string {
    const draft = this.draft();
    if (draft?.estProprietaire === false) {
      return draft.annonceurEmail?.trim() ?? '';
    }
    return draft?.annonceurEmail?.trim() || this.session.user()?.email?.trim() || '';
  }

  readonly form = this.formBuilder.nonNullable.group({
    prix: this.formBuilder.control<number | null>(null, Validators.min(1)),
    phoneNumber: ['', [Validators.pattern(PUBLICATION_PHONE_PATTERN)]],
  });

  ngOnInit(): void {
    window.scrollTo({
      top: 0,
      left: 0,
      behavior: 'instant',
    });
    this.form.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
      if (this.workspace && this.form.dirty && this.draftId !== null) {
        this.workspace.stageFields(this.draftId, { prix: this.form.controls.prix.value });
        if (this.isListingOwner() && this.form.controls.phoneNumber.dirty) {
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
          const owner = draft.estProprietaire !== false;
          const initialPhone = !owner
            ? (draft.annonceurTelephone ?? '')
            : draft.statutPublication !== 'Brouillon' && draft.annonceurTelephone !== undefined
              ? (draft.annonceurTelephone ?? '')
              : (this.workspace?.stagedPhone(id) ??
                draft.annonceurTelephone ??
                this.session.user()?.phoneNumber ??
                '');

          this.form.patchValue(
            {
              prix: draft.prix && draft.prix > 0 ? draft.prix : null,
              phoneNumber: initialPhone,
            },
            { emitEvent: false },
          );
          if (!owner) {
            this.form.controls.phoneNumber.disable({ emitEvent: false });
          } else {
            this.form.controls.phoneNumber.enable({ emitEvent: false });
          }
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

  hasPhoneError(): boolean {
    const control = this.form.controls.phoneNumber;
    return control.touched && control.hasError('pattern');
  }

  hasContactError(): boolean {
    return (
      this.publicationError() &&
      !this.contactEmail() &&
      !this.form.controls.phoneNumber.value.trim()
    );
  }

  missingFieldLabelKey(field: string): string {
    return missingFieldLabelKey(field);
  }

  missingFieldStepKey(field: string): string {
    return missingFieldStepKey(field);
  }

  private persist(publishAfterSave: boolean): void {
    const draft = this.draft();
    const id = this.draftId;
    const shouldPublish = publishAfterSave && draft?.statutPublication === 'Brouillon';
    const shouldValidate = shouldPublish || draft?.statutPublication === 'Publiee';
    this.form.markAllAsTouched();
    const phoneNumber = this.form.controls.phoneNumber.value.trim();
    if (
      draft === null ||
      id === null ||
      this.saving() ||
      this.publishing() ||
      (!shouldValidate && this.form.invalid)
    ) {
      return;
    }

    const user = this.session.user();
    if (user === null) {
      this.submitError.set(true);
      return;
    }

    const isOwner = draft.estProprietaire !== false;
    const {
      id: _id,
      statutPublication: _statutPublication,
      cheminPeb: _cheminPeb,
      identifiantAdresseBest: _addressId,
      region: _region,
      annonceurNom: _annonceurNom,
      annonceurEmail: _annonceurEmail,
      annonceurTelephone: _annonceurTelephone,
      estProprietaire: _estProprietaire,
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

    if (this.workspace && shouldValidate) {
      this.workspace.stageFields(id, { prix: request.prix });
      if (isOwner && (shouldPublish || this.form.controls.phoneNumber.dirty)) {
        this.workspace.stagePhone(id, phoneNumber);
      }
    }

    const effectiveEmail = this.contactEmail();
    const effectivePhone = isOwner ? phoneNumber : (draft.annonceurTelephone?.trim() ?? '');
    const invalidFields: string[] = [];
    if (shouldValidate && (request.prix == null || this.form.controls.prix.invalid))
      invalidFields.push('prix');
    if (shouldValidate && !effectiveEmail && !effectivePhone) invalidFields.push('contact.moyen');
    if (shouldValidate && isOwner && phoneNumber && this.form.controls.phoneNumber.invalid)
      invalidFields.push('contact.telephone');
    const preflight: Observable<PropertyDraftCompleteness | null> =
      (shouldPublish && this.workspace) || invalidFields.length > 0
        ? this.publishApi.getCompleteness(id)
        : of(null);

    preflight
      .pipe(
        switchMap((status) => {
          if (status) {
            const missing = [...new Set([...status.champsManquants, ...invalidFields])];
            if (missing.length > 0) {
              this.completeness.set({ estComplet: false, champsManquants: missing });
              this.publicationError.set(true);
              return EMPTY;
            }
          }
          return this.publishApi.updateDraft(id, request);
        }),
        tap(() => this.draft.set({ ...draft, ...request })),
        switchMap(() => {
          if (this.workspace) {
            if (isOwner && this.form.controls.phoneNumber.dirty) {
              this.workspace.stagePhone(id, phoneNumber);
            }
            return this.workspace.save(id, draft.statutPublication);
          }
          if (!isOwner) {
            return of(null);
          }
          return this.authApi
            .updateProfile(profileRequest)
            .pipe(tap((updatedUser) => this.session.updateCurrentUser(updatedUser)));
        }),
        switchMap(() => (shouldPublish ? this.publishApi.getCompleteness(id) : of(null))),
        switchMap((completeness) => {
          if (!completeness) {
            this.saveSucceeded.set(true);
            this.form.markAsPristine();
            return of(null);
          }
          this.completeness.set(completeness);
          if (!completeness.estComplet) {
            this.publicationError.set(true);
            return EMPTY;
          }
          return this.publishApi.publish(id);
        }),
        returnAfterDraftSave(this.router, !shouldPublish),
        takeUntilDestroyed(this.destroyRef),
        finalize(() => activity.set(false)),
      )
      .subscribe({
        next: (result) => {
          if (!result) return;
          this.published.set(result.statutPublication === 'Publiee');
          void this.router.navigate(
            result.statutPublication === 'Publiee'
              ? ['/properties', this.workspace?.serverId(id) ?? id]
              : ['/account/properties'],
          );
        },
        error: (error: HttpErrorResponse) => {
          if (error instanceof PublicationReadinessError) return;
          const missing = error.error?.champsManquants;
          const quota = advertisementQuotaInfo(error);
          if (quota !== null) {
            this.quotaLimit.set(quota.limit);
            this.quotaCurrent.set(quota.current);
          } else if (Array.isArray(missing)) {
            this.completeness.set({ estComplet: false, champsManquants: missing });
            this.publicationError.set(true);
          } else if (shouldPublish) {
            this.publicationError.set(true);
          } else {
            this.submitError.set(true);
          }
        },
      });
  }
}

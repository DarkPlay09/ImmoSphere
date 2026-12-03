import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { finalize, forkJoin } from 'rxjs';

import { PropertySearchOptionsService } from '../../../../shared/properties/data-access/property-search-options.service';
import { PropertySearchOption } from '../../../../shared/properties/models/property-search-options.model';
import {
  PropertyDraftDetail,
  PublishPropertyApiService,
  UpdatePropertyDraftRequest,
} from '../../data-access/publish-property-api.service';

@Component({
  selector: 'app-publish-property-location',
  standalone: true,
  imports: [ReactiveFormsModule, TranslatePipe],
  templateUrl: './location.component.html',
  styleUrl: './location.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LocationComponent implements OnInit {
  private readonly formBuilder = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly publishApi = inject(PublishPropertyApiService);
  private readonly optionsService = inject(PropertySearchOptionsService);
  private readonly destroyRef = inject(DestroyRef);

  readonly steps = ['property', 'location', 'features', 'presentation', 'price'] as const;
  readonly provinces = signal<PropertySearchOption[]>([]);
  readonly loading = signal(true);
  readonly loadError = signal(false);
  readonly saving = signal(false);
  readonly saveSucceeded = signal(false);
  readonly submitError = signal(false);
  readonly continuing = signal(false);

  private readonly draft = signal<PropertyDraftDetail | null>(null);
  private draftId: number | null = null;

  readonly form = this.formBuilder.group({
    rue: ['', [Validators.required, Validators.maxLength(150)]],
    numero: ['', [Validators.required, Validators.maxLength(20)]],
    boite: ['', Validators.maxLength(20)],
    codePostal: ['', [Validators.required, Validators.pattern(/^\d{4}$/)]],
    localite: ['', [Validators.required, Validators.maxLength(100)]],
    provinceId: this.formBuilder.control<number | null>(null, Validators.required),
    adresseConfidentielle: this.formBuilder.nonNullable.control(true),
  });

  ngOnInit(): void {
    this.loadDraft();
  }

  loadDraft(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));
    if (!Number.isInteger(id) || id <= 0) {
      this.loading.set(false);
      this.loadError.set(true);
      return;
    }

    this.draftId = id;
    this.loading.set(true);
    this.loadError.set(false);

    forkJoin({
      draft: this.publishApi.getDraft(id),
      options: this.optionsService.getOptions(),
    })
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.loading.set(false)),
      )
      .subscribe({
        next: ({ draft, options }) => {
          this.draft.set(draft);
          this.provinces.set(options.provinces);
          this.form.patchValue({
            rue: draft.rue ?? '',
            numero: draft.numero ?? '',
            boite: draft.boite ?? '',
            codePostal: draft.codePostal ?? '',
            localite: draft.localite ?? '',
            provinceId: draft.provinceId ?? null,
            adresseConfidentielle: draft.adresseConfidentielle ?? true,
          });
        },
        error: () => this.loadError.set(true),
      });
  }

  hasError(controlName: keyof typeof this.form.controls, error: string): boolean {
    const control = this.form.controls[controlName];
    return control.touched && control.hasError(error);
  }

  cancel(): void {
    void this.router.navigate(['/']);
  }

  backToPropertyType(): void {
    if (this.draftId !== null) {
      void this.router.navigate(['/publier-un-bien'], {
        queryParams: { draftId: this.draftId },
      });
    }
  }

  saveDraft(continueAfterSave = false): void {
    const draft = this.draft();
    const id = this.draftId;

    this.form.markAllAsTouched();
    if (draft === null || id === null || this.form.invalid || this.saving()) {
      return;
    }

    this.saving.set(true);
    this.continuing.set(continueAfterSave);
    this.saveSucceeded.set(false);
    this.submitError.set(false);

    this.publishApi
      .updateDraft(id, this.toUpdateRequest(draft))
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => {
          this.saving.set(false);
          this.continuing.set(false);
        }),
      )
      .subscribe({
        next: () => {
          this.draft.set({ ...draft, ...this.toUpdateRequest(draft) });
          this.saveSucceeded.set(true);
          if (continueAfterSave) {
            void this.router.navigate(['/publier-un-bien', id, 'caracteristiques']);
          }
        },
        error: () => this.submitError.set(true),
      });
  }

  private toUpdateRequest(draft: PropertyDraftDetail): UpdatePropertyDraftRequest {
    const values = this.form.getRawValue();
    const {
      id: _id,
      statutPublication: _statutPublication,
      cheminPeb: _cheminPeb,
      ...persistedValues
    } = draft;

    return {
      ...persistedValues,
      rue: (values.rue ?? '').trim(),
      numero: (values.numero ?? '').trim(),
      boite: (values.boite ?? '').trim() || null,
      codePostal: (values.codePostal ?? '').trim(),
      localite: (values.localite ?? '').trim(),
      provinceId: values.provinceId,
      adresseConfidentielle: values.adresseConfidentielle,
    };
  }
}

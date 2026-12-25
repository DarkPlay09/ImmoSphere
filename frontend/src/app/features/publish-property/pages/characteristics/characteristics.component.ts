import { LOCAL_DRAFT_ID, PublicationWorkspaceApi } from '../../data-access/publication-workspace.api';
import { PublicationSaveValidationComponent } from '../../components/publication-save-validation.component';
import { PublicationReadinessError } from '../../utils/publication-readiness';
import { returnAfterDraftSave } from '../../utils/return-after-draft-save';
import {
  navigateToPublicationStep,
  PUBLICATION_STEPS,
  PublicationStep,
} from '../../utils/publication-steps';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  OnInit,
  computed,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { finalize, forkJoin, map, merge, of, switchMap } from 'rxjs';

import { PropertySearchOptionsService } from '../../../../shared/properties/data-access/property-search-options.service';
import { PropertySearchOption } from '../../../../shared/properties/models/property-search-options.model';
import {
  findPebStep,
  getPebScale,
  pebRegionFromProvince,
} from '../../../../shared/properties/models/peb-scale.model';
import {
  PropertyDraftDetail,
  PropertyDraftDocument,
  PublishPropertyApiService,
  UpdatePropertyDraftRequest,
} from '../../data-access/publish-property-api.service';
import { focusControl, focusFirstInvalidField, invalidFields } from '../../utils/invalid-fields';
import { CHARACTERISTICS_VALIDATED_FIELDS } from './characteristics-fields';

const MAX_PEB_FILE_SIZE = 10 * 1024 * 1024;
const MAX_ADDITIONAL_DOCUMENTS = 20;
const MAX_ADDITIONAL_DOCUMENT_SIZE = 10 * 1024 * 1024;

const EQUIPMENTS = [
  { key: 'garage', icon: 'garage' },
  { key: 'parking', icon: 'local_parking' },
  { key: 'jardin', icon: 'yard' },
  { key: 'terrasse', icon: 'deck' },
  { key: 'balcon', icon: 'balcony' },
  { key: 'cave', icon: 'door_sliding' },
  { key: 'grenier', icon: 'roofing' },
  { key: 'ascenseur', icon: 'elevator' },
  { key: 'piscine', icon: 'pool' },
  { key: 'cheminee', icon: 'fireplace' },
] as const;

type EquipmentKey = (typeof EQUIPMENTS)[number]['key'];
type CounterKey =
  'nombreChambres' | 'nombreSallesDeBain' | 'nombreToilettes' | 'nombreEtages' | 'etage';

@Component({
  selector: 'app-publish-property-characteristics',
  standalone: true,
  imports: [ReactiveFormsModule, TranslatePipe, PublicationSaveValidationComponent],
  templateUrl: './characteristics.component.html',
  styleUrl: './characteristics.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CharacteristicsComponent implements OnInit {
  private readonly formBuilder = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly publishApi = inject(PublishPropertyApiService);
  private readonly workspace = this.publishApi instanceof PublicationWorkspaceApi ? this.publishApi : null;
  private readonly optionsService = inject(PropertySearchOptionsService);
  private readonly destroyRef = inject(DestroyRef);

  readonly steps = PUBLICATION_STEPS;

  goToStep(step: PublicationStep): void {
    if (this.draftId !== null) navigateToPublicationStep(this.router, this.draftId, step);
  }
  readonly equipments = EQUIPMENTS;
  readonly pebs = signal<PropertySearchOption[]>([]);
  readonly provinces = signal<PropertySearchOption[]>([]);
  readonly states = signal<PropertySearchOption[]>([]);
  readonly heatingTypes = signal<PropertySearchOption[]>([]);
  readonly loading = signal(true);
  readonly loadError = signal(false);
  readonly saving = signal(false);
  readonly saveSucceeded = signal(false);
  readonly submitError = signal(false);
  readonly continuing = signal(false);
  readonly selectedPebFile = signal<File | null>(null);
  readonly existingPebFileName = signal<string | null>(null);
  readonly fileErrorKey = signal<string | null>(null);
  readonly additionalDocuments = signal<PropertyDraftDocument[]>([]);
  readonly additionalDocumentErrorKey = signal<string | null>(null);
  readonly addingDocuments = signal(false);
  readonly maxAdditionalDocuments = MAX_ADDITIONAL_DOCUMENTS;

  private readonly draft = signal<PropertyDraftDetail | null>(null);
  protected readonly saveLabelKey = computed(() => this.draft()?.statutPublication === 'Publiee'
    ? 'publishProperty.actions.savePublished'
    : 'publishProperty.actions.save');
  private readonly formElement = viewChild<ElementRef<HTMLFormElement>>('formElement');
  /** Résumé d'erreurs affiché après une tentative d'envoi invalide, puis tenu à jour pendant la correction. */
  private readonly showErrorSummary = signal(false);
  private draftId: number | null = null;

  readonly form = this.formBuilder.group({
    surfaceHabitable: this.formBuilder.control<number | null>(null, Validators.min(1)),
    surfaceTerrain: this.formBuilder.control<number | null>(null, Validators.min(0)),
    surfaceTerrasse: this.formBuilder.control<number | null>(null, Validators.min(0)),
    surfaceJardin: this.formBuilder.control<number | null>(null, Validators.min(0)),
    nombreChambres: this.formBuilder.nonNullable.control(0, Validators.min(0)),
    nombreSallesDeBain: this.formBuilder.nonNullable.control(0, Validators.min(0)),
    nombreToilettes: this.formBuilder.nonNullable.control(0, Validators.min(0)),
    nombreEtages: this.formBuilder.nonNullable.control(0, Validators.min(0)),
    etage: this.formBuilder.control<number | null>(null, Validators.min(0)),
    garage: this.formBuilder.nonNullable.control(false),
    parking: this.formBuilder.nonNullable.control(false),
    jardin: this.formBuilder.nonNullable.control(false),
    terrasse: this.formBuilder.nonNullable.control(false),
    balcon: this.formBuilder.nonNullable.control(false),
    cave: this.formBuilder.nonNullable.control(false),
    grenier: this.formBuilder.nonNullable.control(false),
    ascenseur: this.formBuilder.nonNullable.control(false),
    piscine: this.formBuilder.nonNullable.control(false),
    cheminee: this.formBuilder.nonNullable.control(false),
    anneeConstruction: this.formBuilder.control<number | null>(null, [
      Validators.min(1),
      Validators.max(new Date().getFullYear()),
    ]),
    etatId: this.formBuilder.control<number | null>(null),
    typeChauffageId: this.formBuilder.control<number | null>(null),
    pebBienId: this.formBuilder.control<number | null>(null),
    consommationEnergie: this.formBuilder.control<number | null>(null),
    numeroPeb: ['', Validators.maxLength(100)],
  });

  private readonly formStatus = toSignal(this.form.statusChanges, { initialValue: this.form.status });

  readonly pebRegion = computed(() => {
    const draft = this.draft();
    if (!draft?.codePostal?.trim() || !draft.localite?.trim()) {
      return null;
    }
    if (draft.region) {
      return draft.region;
    }
    if (!draft.provinceId) {
      return null;
    }
    const province = this.provinces().find(({ id }) => id === draft.provinceId)?.libelle;
    return pebRegionFromProvince(province);
  });

  readonly pebRegionLabelKey = computed(() => {
    const region = this.pebRegion();
    return region ? `publishProperty.featuresStep.peb.regions.${region}` : null;
  });

  readonly regionalPebOptions = computed(() => {
    const optionsByLabel = new Map(this.pebs().map((option) => [option.libelle.toUpperCase(), option]));
    return getPebScale(this.pebRegion()).flatMap((step) => {
      const option = optionsByLabel.get(step.rating);
      const selectedTextColor = ['A++', 'A+', 'F', 'G'].includes(step.rating) ? '#fff' : '#000';
      return option ? [{ ...option, range: step.range, color: step.color, selectedTextColor }] : [];
    });
  });

  readonly errorSummary = computed(() => {
    this.formStatus();
    return this.showErrorSummary() ? invalidFields(this.form.controls, CHARACTERISTICS_VALIDATED_FIELDS) : [];
  });

  ngOnInit(): void {
    window.scrollTo({
      top: 0,
      left: 0,
      behavior: 'instant',
    });
    this.form.controls.consommationEnergie.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.synchronizePebSelection());
    merge(
      this.form.controls.consommationEnergie.valueChanges,
      this.form.controls.numeroPeb.valueChanges,
    )
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.synchronizeHeatingRequirement());
    this.form.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
      if (this.workspace && this.form.dirty && this.draftId !== null) {
        this.workspace.stageFields(this.draftId, this.form.getRawValue());
      }
    });
    this.loadDraft();
  }

  /** Lien du résumé d'erreurs : amène au champ concerné. */
  focusField(controlName: string): void {
    const form = this.formElement()?.nativeElement;
    if (form) {
      focusControl(form, controlName);
    }
  }

  loadDraft(): void {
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
      options: this.optionsService.getOptions(),
      documents: this.publishApi.getAdditionalDocuments(id),
    })
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.loading.set(false)),
      )
      .subscribe({
        next: ({ draft, options, documents }) => {
          this.draft.set(draft);
          this.pebs.set(options.pebs);
          this.provinces.set(options.provinces);
          this.states.set(options.etats);
          this.heatingTypes.set(options.typesChauffage ?? []);
          this.additionalDocuments.set(documents);
          this.existingPebFileName.set(this.fileNameFromPath(draft.cheminPeb));
          this.form.patchValue({
            surfaceHabitable: draft.surfaceHabitable ?? null,
            surfaceTerrain: draft.surfaceTerrain ?? null,
            surfaceTerrasse: draft.surfaceTerrasse ?? null,
            surfaceJardin: draft.surfaceJardin ?? null,
            nombreChambres: draft.nombreChambres ?? 0,
            nombreSallesDeBain: draft.nombreSallesDeBain ?? 0,
            nombreToilettes: draft.nombreToilettes ?? 0,
            nombreEtages: draft.nombreEtages ?? 0,
            etage: draft.etage ?? null,
            garage: draft.garage ?? false,
            parking: draft.parking ?? false,
            jardin: draft.jardin ?? false,
            terrasse: draft.terrasse ?? false,
            balcon: draft.balcon ?? false,
            cave: draft.cave ?? false,
            grenier: draft.grenier ?? false,
            ascenseur: draft.ascenseur ?? false,
            piscine: draft.piscine ?? false,
            cheminee: draft.cheminee ?? false,
            anneeConstruction: draft.anneeConstruction ?? null,
            etatId: draft.etatId ?? null,
            typeChauffageId: draft.typeChauffageId ?? null,
            pebBienId: draft.pebBienId ?? null,
            consommationEnergie: draft.consommationEnergie ?? null,
            numeroPeb: draft.numeroPeb ?? '',
          });
          this.synchronizePebSelection();
          this.synchronizeHeatingRequirement();
        },
        error: () => this.loadError.set(true),
      });
  }

  hasError(controlName: keyof typeof this.form.controls, error: string): boolean {
    const control = this.form.controls[controlName];
    return control.touched && control.hasError(error);
  }

  isHeatingRequired(): boolean {
    return this.form.controls.typeChauffageId.hasValidator(Validators.required);
  }

  adjustCounter(controlName: CounterKey, delta: number): void {
    const control = this.form.controls[controlName];
    control.setValue(Math.max(0, (control.value ?? 0) + delta));
    control.markAsDirty();
    this.resetSaveState();
  }

  selectedEquipmentCount(): number {
    return this.equipments.filter((equipment) => this.form.controls[equipment.key].value).length;
  }

  selectedPebLabel(): string | null {
    const consumption = this.form.controls.consommationEnergie.value;
    return consumption === null || !Number.isFinite(consumption)
      ? null
      : findPebStep(this.pebRegion(), consumption)?.rating ?? null;
  }

  onPebFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0] ?? null;
    this.fileErrorKey.set(null);

    if (file === null) {
      this.selectedPebFile.set(null);
      this.synchronizeHeatingRequirement();
      return;
    }

    const isPdf = file.type === 'application/pdf' || file.name.toLowerCase().endsWith('.pdf');
    if (!isPdf) {
      this.selectedPebFile.set(null);
      this.fileErrorKey.set('publishProperty.featuresStep.errors.pebFormat');
      input.value = '';
      this.synchronizeHeatingRequirement();
      return;
    }

    if (file.size > MAX_PEB_FILE_SIZE) {
      this.selectedPebFile.set(null);
      this.fileErrorKey.set('publishProperty.featuresStep.errors.pebSize');
      input.value = '';
      this.synchronizeHeatingRequirement();
      return;
    }

    this.selectedPebFile.set(file);
    this.synchronizeHeatingRequirement();
    if (this.draftId !== null) this.workspace?.uploadPeb(this.draftId, file).subscribe();
    this.resetSaveState();
  }

  onAdditionalDocumentsSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const files = Array.from(input.files ?? []);
    this.additionalDocumentErrorKey.set(null);
    input.value = '';
    if (files.length === 0) return;
    if (this.additionalDocuments().length + files.length > MAX_ADDITIONAL_DOCUMENTS) {
      this.additionalDocumentErrorKey.set('publishProperty.featuresStep.documents.errors.limit');
      return;
    }
    if (files.some((file) => file.type !== 'application/pdf' && !file.name.toLowerCase().endsWith('.pdf'))) {
      this.additionalDocumentErrorKey.set('publishProperty.featuresStep.documents.errors.format');
      return;
    }
    if (files.some((file) => file.size > MAX_ADDITIONAL_DOCUMENT_SIZE)) {
      this.additionalDocumentErrorKey.set('publishProperty.featuresStep.documents.errors.size');
      return;
    }
    const id = this.draftId;
    if (id === null || this.addingDocuments()) return;

    this.addingDocuments.set(true);
    forkJoin(files.map((file) => this.publishApi.uploadAdditionalDocument(id, file)))
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.addingDocuments.set(false)),
      )
      .subscribe({
        next: (documents) => {
          this.additionalDocuments.update((current) => [...current, ...documents]);
          this.resetSaveState();
        },
        error: () => this.additionalDocumentErrorKey.set(
          'publishProperty.featuresStep.documents.errors.upload',
        ),
      });
  }

  deleteAdditionalDocument(documentId: number): void {
    const id = this.draftId;
    if (id === null) return;
    this.additionalDocumentErrorKey.set(null);
    this.publishApi.deleteAdditionalDocument(id, documentId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.additionalDocuments.update((documents) =>
            documents.filter((document) => document.id !== documentId),
          );
          this.resetSaveState();
        },
        error: () => this.additionalDocumentErrorKey.set(
          'publishProperty.featuresStep.documents.errors.delete',
        ),
      });
  }

  documentSize(size: number): string {
    return size < 1024 * 1024
      ? `${Math.max(1, Math.round(size / 1024))} Ko`
      : `${(size / (1024 * 1024)).toFixed(1)} Mo`;
  }

  backToLocation(): void {
    if (this.draftId !== null) {
      void this.router.navigate(['/publier-un-bien', this.draftId, 'localisation']);
    }
  }

  saveDraft(continueAfterSave = false): void {
    const draft = this.draft();
    const id = this.draftId;

    this.form.markAllAsTouched();
    if (this.hasBlockingFormErrors()) {
      this.revealInvalidFields();
      return;
    }
    if (draft === null || id === null || this.saving()) {
      return;
    }

    this.showErrorSummary.set(false);
    const updateRequest = this.toUpdateRequest(draft);
    const selectedFile = this.selectedPebFile();
    this.saving.set(true);
    this.continuing.set(continueAfterSave);
    this.saveSucceeded.set(false);
    this.submitError.set(false);

    this.publishApi
      .updateDraft(id, updateRequest)
      .pipe(
        switchMap(() =>
          selectedFile === null
            ? of(null)
            : this.publishApi.uploadPeb(id, selectedFile).pipe(map((response) => response.url)),
        ),
        switchMap((pebPath) => this.workspace && !continueAfterSave
          ? this.workspace.save(id, draft.statutPublication).pipe(map(() => pebPath))
          : of(pebPath)),
        returnAfterDraftSave(this.router, !continueAfterSave),
        takeUntilDestroyed(this.destroyRef),
        finalize(() => {
          this.saving.set(false);
          this.continuing.set(false);
        }),
      )
      .subscribe({
        next: (pebPath) => {
          this.draft.set({
            ...draft,
            ...updateRequest,
            cheminPeb: pebPath ?? draft.cheminPeb,
          });
          if (selectedFile !== null) {
            this.existingPebFileName.set(selectedFile.name);
            this.selectedPebFile.set(null);
          }
          this.saveSucceeded.set(true);
          this.form.markAsPristine();
          if (continueAfterSave) {
            void this.router.navigate(['/publier-un-bien', id, 'presentation']);
          }
        },
        error: (error: unknown) => {
          if (!(error instanceof PublicationReadinessError)) this.submitError.set(true);
        },
      });
  }

  equipmentLabelKey(key: EquipmentKey): string {
    return `publishProperty.featuresStep.equipments.items.${key}`;
  }

  /** I7 : résumé en haut du formulaire, puis défilement et focus sur le premier champ en erreur. */
  private revealInvalidFields(): void {
    this.showErrorSummary.set(true);
    const form = this.formElement()?.nativeElement;
    if (form) {
      focusFirstInvalidField(form, this.form.controls);
    }
  }

  private resetSaveState(): void {
    this.saveSucceeded.set(false);
    this.submitError.set(false);
  }

  private synchronizePebSelection(): void {
    const consumption = this.form.controls.consommationEnergie.value;
    const rating = consumption === null || !Number.isFinite(consumption)
      ? null
      : findPebStep(this.pebRegion(), consumption)?.rating ?? null;
    const pebId = rating === null
      ? null
      : this.pebs().find((peb) => peb.libelle.trim().toUpperCase() === rating)?.id ?? null;
    if (this.form.controls.pebBienId.value !== pebId) {
      this.form.controls.pebBienId.setValue(pebId, { emitEvent: false });
    }
  }

  private synchronizeHeatingRequirement(): void {
    const values = this.form.getRawValue();
    const pebMentionne = values.consommationEnergie !== null
      || Boolean(values.numeroPeb?.trim())
      || this.selectedPebFile() !== null
      || this.existingPebFileName() !== null;
    const control = this.form.controls.typeChauffageId;

    if (pebMentionne) {
      control.addValidators(Validators.required);
    } else {
      control.removeValidators(Validators.required);
    }
    control.updateValueAndValidity({ emitEvent: false });
  }

  private hasBlockingFormErrors(): boolean {
    return Object.entries(this.form.controls).some(([controlName, control]) => {
      if (!control.invalid) {
        return false;
      }

      const errors = Object.keys(control.errors ?? {});
      return controlName !== 'typeChauffageId'
        || errors.some((error) => error !== 'required');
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

    // Les contrôles du formulaire portent les noms des champs de la requête.
    return { ...persistedValues, ...values, numeroPeb: (values.numeroPeb ?? '').trim() || null };
  }

  private fileNameFromPath(path: string | null | undefined): string | null {
    if (!path) {
      return null;
    }

    return path.split(/[\\/]/).pop() ?? null;
  }
}

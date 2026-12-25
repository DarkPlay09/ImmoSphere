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
  computed,
  DestroyRef,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { finalize, map, of, switchMap } from 'rxjs';

import { AuthSessionService } from '../../../auth/data-access/auth-session.service';
import { PropertySearchOptionsService } from '../../../../shared/properties/data-access/property-search-options.service';
import { PropertySearchOption } from '../../../../shared/properties/models/property-search-options.model';
import {
  advertisementQuotaInfo,
  quotaFeedbackForRole,
} from '../../data-access/advertisement-quota';
import { PublishPropertyApiService } from '../../data-access/publish-property-api.service';

interface ChoicePresentation {
  translationKey: string;
  icon: string;
}

const TRANSACTION_PRESENTATIONS: Record<string, ChoicePresentation> = {
  vente: { translationKey: 'sell', icon: 'sell' },
  location: { translationKey: 'rent', icon: 'key' },
  viager: { translationKey: 'lifeAnnuity', icon: 'schedule' },
};

const PROPERTY_PRESENTATIONS: Record<string, ChoicePresentation> = {
  maison: { translationKey: 'house', icon: 'home' },
  appartement: { translationKey: 'apartment', icon: 'apartment' },
  studio: { translationKey: 'studio', icon: 'single_bed' },
  villa: { translationKey: 'villa', icon: 'villa' },
  terrain: { translationKey: 'land', icon: 'landscape' },
  commercebureau: { translationKey: 'commercial', icon: 'storefront' },
};

@Component({
  selector: 'app-property-type',
  standalone: true,
  imports: [RouterLink, TranslatePipe, PublicationSaveValidationComponent],
  templateUrl: './property-type.component.html',
  styleUrl: './property-type.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PropertyTypeComponent implements OnInit {
  private readonly optionsService = inject(PropertySearchOptionsService);
  private readonly publishApi = inject(PublishPropertyApiService);
  private readonly workspace =
    this.publishApi instanceof PublicationWorkspaceApi ? this.publishApi : null;
  private readonly destroyRef = inject(DestroyRef);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly session = inject(AuthSessionService, { optional: true });

  readonly steps = PUBLICATION_STEPS;

  goToStep(step: PublicationStep): void {
    if (step !== 'property') this.saveDraft(true, step);
  }
  readonly transactionTypes = signal<PropertySearchOption[]>([]);
  readonly propertyTypes = signal<PropertySearchOption[]>([]);
  readonly configurationTypes = signal<PropertySearchOption[]>([]);
  readonly selectedTransactionId = signal<number | null>(null);
  readonly selectedPropertyTypeId = signal<number | null>(null);
  readonly selectedConfigurationId = signal<number | null>(null);
  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly loadError = signal(false);
  readonly submitError = signal(false);
  readonly quotaLimit = signal<number | null>(null);
  readonly quotaCurrent = signal<number | null>(null);
  readonly quotaGuidance = computed(() => quotaFeedbackForRole(this.session?.user()?.role));
  readonly savedDraftId = signal<number | null>(null);
  private readonly publishedListing = signal(false);
  protected readonly saveLabelKey = computed(() => this.publishedListing()
    ? 'publishProperty.actions.savePublished'
    : 'publishProperty.actions.save');
  readonly saveSucceeded = signal(false);

  ngOnInit(): void {
    window.scrollTo({
      top: 0,
      left: 0,
      behavior: 'instant',
    });
    this.loadOptions();
  }

  loadOptions(): void {
    this.loading.set(true);
    this.loadError.set(false);

    const draftId = this.readDraftId();

    this.optionsService
      .getOptions()
      .pipe(
        switchMap((options) =>
          draftId === null
            ? (this.workspace?.resumeLocalDraft() ?? of(null)).pipe(
                map((draft) => ({ options, draft })),
              )
            : this.publishApi.getDraft(draftId).pipe(map((draft) => ({ options, draft }))),
        ),
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.loading.set(false)),
      )
      .subscribe({
        next: ({ options, draft }) => {
          this.publishedListing.set(draft?.statutPublication === 'Publiee');
          this.transactionTypes.set(
            this.sortByPresentation(options.typesTransactions, TRANSACTION_PRESENTATIONS),
          );
          this.propertyTypes.set(
            this.sortByPresentation(options.typesBiens, PROPERTY_PRESENTATIONS),
          );
          this.configurationTypes.set(options.typesConfiguration ?? []);
          this.selectedTransactionId.set(
            this.findByLabel(options.typesTransactions, 'vente')?.id ?? null,
          );
          this.selectedPropertyTypeId.set(
            this.findByLabel(options.typesBiens, 'maison')?.id ?? null,
          );
          this.selectedConfigurationId.set(
            this.findByLabel(options.typesConfiguration ?? [], '3facades')?.id ?? null,
          );

          if (draft !== null) {
            this.selectedTransactionId.set(draft.typeTransactionId);
            this.selectedPropertyTypeId.set(draft.typeBienId);
            this.selectedConfigurationId.set(draft.typeConfigurationId ?? null);
            this.savedDraftId.set(draft.id);
          }
        },
        error: () => this.loadError.set(true),
      });
  }

  selectTransaction(id: number): void {
    this.selectedTransactionId.set(id);
    this.resetSaveState();
  }

  selectPropertyType(id: number): void {
    this.selectedPropertyTypeId.set(id);
    this.resetSaveState();
  }

  selectConfiguration(id: number): void {
    this.selectedConfigurationId.set(id);
    this.resetSaveState();
  }

  shouldShowConfiguration(): boolean {
    const option = this.propertyTypes().find((item) => item.id === this.selectedPropertyTypeId());
    const label = this.normalize(option?.libelle ?? '');
    return label === 'maison' || label === 'villa';
  }

  presentationForTransaction(label: string): ChoicePresentation {
    return (
      TRANSACTION_PRESENTATIONS[this.normalize(label)] ?? {
        translationKey: 'other',
        icon: 'real_estate_agent',
      }
    );
  }

  presentationForProperty(label: string): ChoicePresentation {
    return (
      PROPERTY_PRESENTATIONS[this.normalize(label)] ?? { translationKey: 'other', icon: 'domain' }
    );
  }

  saveDraft(continueAfterSave = false, nextStep: PublicationStep = 'location'): void {
    const typeBienId = this.selectedPropertyTypeId();
    const typeTransactionId = this.selectedTransactionId();

    if (typeBienId === null || typeTransactionId === null || this.saving()) {
      return;
    }

    this.saving.set(true);
    this.submitError.set(false);
    this.quotaLimit.set(null);
    this.quotaCurrent.set(null);
    this.saveSucceeded.set(false);

    const existingDraftId = this.savedDraftId();
    const typeConfigurationId = this.shouldShowConfiguration()
      ? this.selectedConfigurationId()
      : null;

    const saveRequest$ =
      existingDraftId === null
        ? this.publishApi.createDraft({ typeBienId, typeTransactionId }).pipe(
            switchMap((draft) =>
              this.publishApi
                .updateDraft(draft.id, {
                  typeBienId,
                  typeTransactionId,
                  typeConfigurationId,
                })
                .pipe(map(() => draft.id)),
            ),
          )
        : this.publishApi.getDraft(existingDraftId).pipe(
            switchMap((draft) => {
              const {
                id: _id,
                statutPublication: _statutPublication,
                cheminPeb: _cheminPeb,
                ...persistedValues
              } = draft;
              return this.publishApi
                .updateDraft(existingDraftId, {
                  ...persistedValues,
                  typeBienId,
                  typeTransactionId,
                  typeConfigurationId,
                })
                .pipe(map(() => existingDraftId));
            }),
          );

    saveRequest$
      .pipe(
        switchMap((id) =>
          this.workspace && !continueAfterSave
            ? this.workspace.save(id, this.publishedListing() ? 'Publiee' : undefined)
            : of(id),
        ),
        returnAfterDraftSave(this.router, !continueAfterSave),
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.saving.set(false)),
      )
      .subscribe({
        next: (draftId) => {
          this.savedDraftId.set(draftId);
          this.saveSucceeded.set(true);
          if (continueAfterSave) {
            navigateToPublicationStep(this.router, draftId, nextStep);
          }
        },
        error: (error: unknown) => {
          if (error instanceof PublicationReadinessError) return;
          const quota = advertisementQuotaInfo(error);
          if (quota !== null) {
            this.quotaLimit.set(quota.limit);
            this.quotaCurrent.set(quota.current);
          } else {
            this.submitError.set(true);
          }
        },
      });
  }

  private resetSaveState(): void {
    this.saveSucceeded.set(false);
    this.submitError.set(false);
    this.quotaLimit.set(null);
    this.quotaCurrent.set(null);
    const typeBienId = this.selectedPropertyTypeId();
    const typeTransactionId = this.selectedTransactionId();
    if (this.workspace && typeBienId !== null && typeTransactionId !== null) {
      const id = this.savedDraftId() ?? LOCAL_DRAFT_ID;
      this.workspace.stageFields(id, {
        typeBienId,
        typeTransactionId,
        typeConfigurationId: this.shouldShowConfiguration() ? this.selectedConfigurationId() : null,
      });
      this.savedDraftId.set(id);
    }
  }

  private readDraftId(): number | null {
    const value = Number(this.route.snapshot.queryParamMap.get('draftId'));
    return Number.isInteger(value) && (value > 0 || (this.workspace && value === LOCAL_DRAFT_ID))
      ? value
      : null;
  }

  private sortByPresentation(
    options: PropertySearchOption[],
    presentations: Record<string, ChoicePresentation>,
  ): PropertySearchOption[] {
    return [...options].sort((a, b) => {
      const keys = Object.keys(presentations);
      return keys.indexOf(this.normalize(a.libelle)) - keys.indexOf(this.normalize(b.libelle));
    });
  }

  private findByLabel(
    options: PropertySearchOption[],
    expected: string,
  ): PropertySearchOption | undefined {
    return options.find((option) => this.normalize(option.libelle) === expected);
  }

  private normalize(value: string): string {
    return value
      .normalize('NFD')
      .replace(/[\u0300-\u036f]/g, '')
      .replace(/[^a-zA-Z0-9]/g, '')
      .toLowerCase();
  }
}

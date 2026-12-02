import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { finalize } from 'rxjs';

import { PropertySearchOptionsService } from '../../../../shared/properties/data-access/property-search-options.service';
import { PropertySearchOption } from '../../../../shared/properties/models/property-search-options.model';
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
  imports: [TranslatePipe],
  templateUrl: './property-type.component.html',
  styleUrl: './property-type.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PropertyTypeComponent implements OnInit {
  private readonly optionsService = inject(PropertySearchOptionsService);
  private readonly publishApi = inject(PublishPropertyApiService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly router = inject(Router);

  readonly steps = ['property', 'location', 'features', 'presentation', 'price'] as const;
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
  readonly savedDraftId = signal<number | null>(null);

  ngOnInit(): void {
    this.loadOptions();
  }

  loadOptions(): void {
    this.loading.set(true);
    this.loadError.set(false);

    this.optionsService
      .getOptions()
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.loading.set(false)),
      )
      .subscribe({
        next: (options) => {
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

  cancel(): void {
    void this.router.navigate(['/']);
  }

  saveDraft(): void {
    const typeBienId = this.selectedPropertyTypeId();
    const typeTransactionId = this.selectedTransactionId();

    if (typeBienId === null || typeTransactionId === null || this.saving()) {
      return;
    }

    if (this.savedDraftId() !== null) {
      return;
    }

    this.saving.set(true);
    this.submitError.set(false);

    this.publishApi
      .createDraft({ typeBienId, typeTransactionId })
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.saving.set(false)),
      )
      .subscribe({
        next: (draft) => this.savedDraftId.set(draft.id),
        error: () => this.submitError.set(true),
      });
  }

  private resetSaveState(): void {
    this.savedDraftId.set(null);
    this.submitError.set(false);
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

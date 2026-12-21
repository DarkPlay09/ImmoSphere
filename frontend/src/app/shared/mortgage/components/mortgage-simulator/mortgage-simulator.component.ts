import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  input,
  OnInit,
  output,
  signal,
} from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { finalize, map } from 'rxjs';

import { DrawerComponent } from '../../../ui/drawer/drawer.component';

import { MortgageRatesApiService } from '../../data-access/mortgage-rates-api.service';
import { MortgageReferenceRate } from '../../models/mortgage-rate.model';

import {
  calculateMortgage,
  MIN_MORTGAGE_DURATION_MONTHS,
  MAX_MORTGAGE_DURATION_MONTHS,
} from '../../utils/mortgage-calculator';

export interface MortgagePropertySummary {
  title: string;
  price: number;
  location?: string;
  imageUrl?: string;
}

@Component({
  selector: 'app-mortgage-simulator',
  standalone: true,
  imports: [DrawerComponent, ReactiveFormsModule, TranslatePipe],
  templateUrl: './mortgage-simulator.component.html',
  styleUrl: './mortgage-simulator.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MortgageSimulatorComponent implements OnInit {
  private readonly api = inject(MortgageRatesApiService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly translate = inject(TranslateService);

  // ==========================================
  // ENTRÉES ET ÉVÉNEMENTS
  // ==========================================

  readonly property = input.required<MortgagePropertySummary>();

  readonly closeRequested = output<void>();

  // ==========================================
  // FORMULAIRE
  // ==========================================

  readonly durationOptions = [10, 15, 20, 25, 30];

  readonly minDuration = MIN_MORTGAGE_DURATION_MONTHS;

  readonly maxDuration = MAX_MORTGAGE_DURATION_MONTHS;

  readonly downPaymentControl = new FormControl<number | null>(0);

  readonly durationControl = new FormControl<number | null>(300);

  readonly downPayment = toSignal(this.downPaymentControl.valueChanges, {
    initialValue: this.downPaymentControl.value,
  });

  readonly durationMonths = toSignal(this.durationControl.valueChanges, {
    initialValue: this.durationControl.value,
  });

  // ==========================================
  // DONNÉES HYPOTHÉCAIRES
  // ==========================================

  readonly referenceRate = signal<MortgageReferenceRate | null>(null);

  readonly loading = signal(false);

  readonly error = signal(false);

  // ==========================================
  // VALIDATION ET CALCULS
  // ==========================================

  readonly propertyPrice = computed(() => this.property().price);

  readonly propertyPriceValid = computed(() => {
    const price = this.propertyPrice();

    return Number.isFinite(price) && price > 0;
  });

  readonly downPaymentValid = computed(() => {
    const value = this.downPayment();

    return (
      this.propertyPriceValid() &&
      value !== null &&
      Number.isFinite(value) &&
      value >= 0 &&
      value <= this.propertyPrice()
    );
  });

  readonly durationValid = computed(() => {
    const value = this.durationMonths();

    return (
      value !== null &&
      Number.isInteger(value) &&
      value >= this.minDuration &&
      value <= this.maxDuration
    );
  });

  readonly sliderValue = computed(() => {
    const value = this.downPayment();

    if (value === null || !Number.isFinite(value)) {
      return 0;
    }

    return Math.max(0, Math.min(value, this.propertyPrice()));
  });

  readonly downPaymentPercent = computed(() => {
    const value = this.downPayment();

    if (!this.downPaymentValid() || value === null) {
      return null;
    }

    return (value / this.propertyPrice()) * 100;
  });

  readonly borrowedAmount = computed(() => {
    const value = this.downPayment();

    if (!this.downPaymentValid() || value === null) {
      return null;
    }

    return this.propertyPrice() - value;
  });

  readonly simulation = computed(() => {
    const rate = this.demoBank()?.rate ?? this.referenceRate()?.annualRatePercent;

    const downPayment = this.downPayment();
    const durationMonths = this.durationMonths();

    if (rate == null || downPayment === null || durationMonths === null) {
      return null;
    }

    return calculateMortgage({
      propertyPrice: this.propertyPrice(),
      downPayment,
      durationMonths,
      annualRatePercent: rate,
    });
  });

  readonly chartBackground = computed(() => {
    const result = this.simulation();

    if (!result || result.totalRepayment === 0) {
      return '#eee9f0';
    }

    const share = result.principalSharePercent;

    return `conic-gradient(
      #521453 0% ${share}%,
      #e9e3ca ${share}% 100%
    )`;
  });

  // ==========================================
  // FORMATAGE LOCALISÉ
  // ==========================================

  private readonly language = toSignal(
    this.translate.onLangChange.pipe(map((event) => event.lang)),
    {
      initialValue: this.translate.getCurrentLang() || 'fr',
    },
  );

  private readonly locale = computed(() => {
    switch (this.language()) {
      case 'nl':
        return 'nl-BE';
      case 'de':
        return 'de-BE';
      case 'en':
        return 'en-GB';
      default:
        return 'fr-BE';
    }
  });

  private readonly moneyFormatter = computed(
    () =>
      new Intl.NumberFormat(this.locale(), {
        style: 'currency',
        currency: 'EUR',
        minimumFractionDigits: 2,
        maximumFractionDigits: 2,
      }),
  );

  private readonly numberFormatter = computed(
    () =>
      new Intl.NumberFormat(this.locale(), {
        maximumFractionDigits: 2,
      }),
  );

  readonly referenceMonthLabel = computed(() => {
    const month = this.referenceRate()?.referenceMonth;

    if (!month || !/^\d{4}-(0[1-9]|1[0-2])$/.test(month)) {
      return month ?? '';
    }

    const date = new Date(`${month}-01T00:00:00Z`);

    return new Intl.DateTimeFormat(this.locale(), {
      month: 'long',
      year: 'numeric',
      timeZone: 'UTC',
    }).format(date);
  });

  readonly demoBanks = [
    { id: 'A', rate: 3.15 },
    { id: 'B', rate: 3.35 },
    { id: 'C', rate: 3.55 },
  ] as const;

  readonly selectedRate = signal<string>(this.demoBanks[0].id);

  readonly demoBank = computed(() =>
    this.demoBanks.find((bank) => bank.id === this.selectedRate()),
  );

  // ==========================================
  // RÉCUPÉRATION DES TAUX
  // ==========================================

  ngOnInit(): void {
    this.loadRates();
  }

  loadRates(): void {
    if (this.loading()) {
      return;
    }

    this.loading.set(true);
    this.error.set(false);
    this.referenceRate.set(null);

    this.api
      .getRates()
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.loading.set(false)),
      )
      .subscribe({
        next: (response) => {
          const rate = response.referenceRate;

          if (!rate || !Number.isFinite(rate.annualRatePercent) || rate.annualRatePercent < 0) {
            this.error.set(true);
            return;
          }

          this.referenceRate.set(rate);
        },
        error: () => {
          this.error.set(true);
        },
      });
  }

  // ==========================================
  // ACTIONS UTILISATEUR
  // ==========================================

  selectDuration(years: number): void {
    this.durationControl.setValue(years * 12);
  }

  updateDownPayment(value: number): void {
    if (Number.isFinite(value)) {
      this.downPaymentControl.setValue(value);
    }
  }

  reset(): void {
    this.downPaymentControl.reset(0);
    this.durationControl.reset(300);
  }

  close(): void {
    this.closeRequested.emit();
  }

  formatMoney(value: number): string {
    return this.moneyFormatter().format(value);
  }

  formatPercent(value: number): string {
    return `${this.numberFormatter().format(value)} %`;
  }

  selectRate(id: string): void {
    if (id !== 'ecb' && !this.demoBanks.some((bank) => bank.id === id)) {
      return;
    }

    this.selectedRate.set(id);

    if (id === 'ecb' && !this.referenceRate()) {
      this.loadRates();
    }
  }
}

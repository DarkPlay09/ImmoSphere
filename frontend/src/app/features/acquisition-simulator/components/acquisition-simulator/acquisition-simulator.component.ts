import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';

import { toObservable, toSignal } from '@angular/core/rxjs-interop';

import { HttpErrorResponse } from '@angular/common/http';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

import { catchError, map, of, switchMap, timer } from 'rxjs';

import { AcquisitionSimulationApiService } from '../../data-access/acquisition-simulation-api.service';

import type {
  AcquisitionSimulationInput,
  AcquisitionSimulationResult,
  BelgianRegion,
} from '../../models/acquisition-simulation.model';

type SimulationRequest = {
  input: AcquisitionSimulationInput;
  version: number;
};

type SimulationResponse =
  | {
      request: SimulationRequest;
      status: 'ready';
      result: AcquisitionSimulationResult;
    }
  | {
      request: SimulationRequest;
      status: 'error';
      errorKey: string;
    };

@Component({
  selector: 'app-acquisition-simulator',
  standalone: true,
  imports: [RouterLink, TranslatePipe],
  templateUrl: './acquisition-simulator.component.html',
  styleUrl: './acquisition-simulator.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AcquisitionSimulatorComponent {
  private readonly api = inject(AcquisitionSimulationApiService);

  readonly purchasePrice = signal<number | null>(null);
  readonly region = signal<BelgianRegion | ''>('');
  readonly eligibleForReducedRegime = signal(false);
  readonly referenceDate = signal(this.getBelgianDate());

  private readonly reloadVersion = signal(0);

  readonly regions: readonly BelgianRegion[] = ['wallonia', 'brussels', 'flanders'];

  readonly priceValid = computed(() => {
    const price = this.purchasePrice();

    return (
      price !== null &&
      Number.isFinite(price) &&
      price > 0 &&
      price <= 100000000 &&
      Math.round(price * 100) / 100 === price
    );
  });

  private readonly request = computed<SimulationRequest | null>(() => {
    const purchasePrice = this.purchasePrice();
    const region = this.region();
    const referenceDate = this.referenceDate();

    if (!this.priceValid() || purchasePrice === null || !region || !referenceDate) {
      return null;
    }

    return {
      input: {
        purchasePrice,
        region,
        eligibleForReducedRegime: this.eligibleForReducedRegime(),
        referenceDate,
      },
      version: this.reloadVersion(),
    };
  });

  private readonly response = toSignal(
    toObservable(this.request).pipe(
      switchMap((request) => {
        if (!request) {
          return of(null);
        }

        return timer(300).pipe(
          switchMap(() => this.api.calculate(request.input)),
          map((result): SimulationResponse => ({
            request,
            status: 'ready',
            result,
          })),
          catchError((error: HttpErrorResponse) =>
            of<SimulationResponse>({
              request,
              status: 'error',
              errorKey: this.getErrorKey(error),
            }),
          ),
        );
      }),
    ),
    { initialValue: null },
  );

  readonly currentResponse = computed(() => {
    const response = this.response();

    return response?.request === this.request() ? response : null;
  });

  readonly loading = computed(() => this.request() !== null && this.currentResponse() === null);

  readonly result = computed(() => {
    const response = this.currentResponse();

    return response?.status === 'ready' ? response.result : null;
  });

  readonly errorKey = computed(() => {
    const response = this.currentResponse();

    return response?.status === 'error' ? response.errorKey : null;
  });

  readonly purchaseShare = computed(() => {
    const result = this.result();

    return result && result.subtotal > 0 ? (result.purchasePrice / result.subtotal) * 100 : 100;
  });

  setPrice(value: string): void {
    this.purchasePrice.set(value.trim() === '' ? null : Number(value));
  }

  setRegion(value: string): void {
    this.region.set(this.regions.find((region) => region === value) ?? '');
  }

  retry(): void {
    this.reloadVersion.update((version) => version + 1);
  }

  formatCurrency(value: number, locale: string): string {
    return new Intl.NumberFormat(locale, {
      style: 'currency',
      currency: 'EUR',
      minimumFractionDigits: 2,
      maximumFractionDigits: 2,
    }).format(value);
  }

  formatPercentage(value: number, locale: string): string {
    return new Intl.NumberFormat(locale, {
      style: 'percent',
      maximumFractionDigits: 2,
    }).format(value);
  }

  private getErrorKey(error: HttpErrorResponse): string {
    if (error.status === 422) {
      return 'acquisitionSimulator.errors.unsupportedDate';
    }

    if (error.status === 400) {
      return 'acquisitionSimulator.errors.invalidParameters';
    }

    return 'acquisitionSimulator.errors.unavailable';
  }

  private getBelgianDate(): string {
    const parts = new Intl.DateTimeFormat('en-GB', {
      timeZone: 'Europe/Brussels',
      year: 'numeric',
      month: '2-digit',
      day: '2-digit',
    }).formatToParts(new Date());

    const getPart = (type: string) => parts.find((part) => part.type === type)?.value;

    return `${getPart('year')}-${getPart('month')}-${getPart('day')}`;
  }
}

import { provideHttpClient } from '@angular/common/http';

import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';

import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';

import { environment } from '../../../../../environments/environments';

import { MortgageRatesResponse } from '../models/mortgage-rate.model';
import { MortgageRatesApiService } from './mortgage-rates-api.service';

describe('MortgageRatesApiService', () => {
  const url = `${environment.apiUrl}/api/mortgage-rates`;

  let service: MortgageRatesApiService;
  let http: HttpTestingController;

  const response: MortgageRatesResponse = {
    referenceRate: {
      annualRatePercent: 3.67,
      referenceMonth: '2026-10',
      source: 'Banque centrale européenne',
      sourceUrl: 'https://data.ecb.europa.eu/',
      retrievedAt: '2026-12-13T12:00:00Z',
      initialFixationOverYears: 10,
      refreshUnavailable: false,
    },
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(MortgageRatesApiService);

    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
  });

  it('récupère le taux hypothécaire de référence', async () => {
    const result = firstValueFrom(service.getRates());

    const request = http.expectOne(url);

    expect(request.request.method).toBe('GET');
    expect(request.request.params.keys()).toEqual([]);

    request.flush(response);

    expect(await result).toEqual(response);
  });

  it('conserve le statut d’actualisation indisponible', async () => {
    const result = firstValueFrom(service.getRates());

    http.expectOne(url).flush({
      referenceRate: {
        ...response.referenceRate,
        refreshUnavailable: true,
      },
    });

    expect((await result).referenceRate.refreshUnavailable).toBe(true);
  });

  it('propage une erreur HTTP 503', async () => {
    const result = firstValueFrom(service.getRates());

    http.expectOne(url).flush(
      {
        code: 'MORTGAGE_RATES_UNAVAILABLE',
        message: 'Aucun taux disponible.',
      },
      {
        status: 503,
        statusText: 'Service Unavailable',
      },
    );

    await expect(result).rejects.toMatchObject({
      status: 503,
      error: {
        code: 'MORTGAGE_RATES_UNAVAILABLE',
      },
    });
  });

  it('propage une erreur réseau', async () => {
    const result = firstValueFrom(service.getRates());

    http.expectOne(url).error(new ProgressEvent('error'));

    await expect(result).rejects.toMatchObject({
      status: 0,
    });
  });
});

import { provideHttpClient } from '@angular/common/http';

import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';

import { TestBed } from '@angular/core/testing';

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import { environment } from '../../../../../environments/environments';

import type {
  AcquisitionSimulationInput,
  AcquisitionSimulationResult,
} from '../models/acquisition-simulation.model';

import { AcquisitionSimulationApiService } from './acquisition-simulation-api.service';

describe('AcquisitionSimulationApiService', () => {
  let service: AcquisitionSimulationApiService;
  let httpTestingController: HttpTestingController;

  const apiUrl = `${environment.apiUrl}/api/acquisition-simulation`;

  const input: AcquisitionSimulationInput = {
    purchasePrice: 300000,
    region: 'wallonia',
    eligibleForReducedRegime: true,
    referenceDate: '2026-12-15',
  };

  const result: AcquisitionSimulationResult = {
    purchasePrice: 300000,
    region: 'wallonia',
    registrationRate: 0.03,
    standardRate: 0.125,
    taxableAmount: 300000,
    allowance: 0,
    registrationFees: 9000,
    standardRegistrationFees: 37500,
    taxSavings: 28500,
    subtotal: 309000,
    referenceDate: '2026-12-15',
    rulesVerifiedUntil: '2026-12-31',
    sourceUrls: ['https://finances.belgium.be'],
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(AcquisitionSimulationApiService);

    httpTestingController = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpTestingController.verify();
  });

  it('crée le service', () => {
    expect(service).toBeTruthy();
  });

  it('transmet les paramètres au backend', () => {
    service.calculate(input).subscribe();

    const request = httpTestingController.expectOne((req) => req.url === apiUrl);

    expect(request.request.method).toBe('GET');

    expect(request.request.params.get('purchasePrice')).toBe('300000');

    expect(request.request.params.get('region')).toBe('wallonia');

    expect(request.request.params.get('eligibleForReducedRegime')).toBe('true');

    expect(request.request.params.get('referenceDate')).toBe('2026-12-15');

    request.flush(result);
  });

  it('retourne le résultat calculé par le backend', () => {
    const next = vi.fn();

    service.calculate(input).subscribe(next);

    const request = httpTestingController.expectOne((req) => req.url === apiUrl);

    request.flush(result);

    expect(next).toHaveBeenCalledWith(result);
  });

  it('transmet le régime fiscal normal', () => {
    service
      .calculate({
        ...input,
        eligibleForReducedRegime: false,
      })
      .subscribe();

    const request = httpTestingController.expectOne((req) => req.url === apiUrl);

    expect(request.request.params.get('eligibleForReducedRegime')).toBe('false');

    request.flush({
      ...result,
      registrationRate: 0.125,
      registrationFees: 37500,
      taxSavings: 0,
      subtotal: 337500,
    });
  });

  it('transmet correctement un prix décimal', () => {
    service
      .calculate({
        ...input,
        purchasePrice: 300000.5,
      })
      .subscribe();

    const request = httpTestingController.expectOne((req) => req.url === apiUrl);

    expect(request.request.params.get('purchasePrice')).toBe('300000.5');

    request.flush({
      ...result,
      purchasePrice: 300000.5,
      taxableAmount: 300000.5,
      registrationFees: 9000.02,
      standardRegistrationFees: 37500.06,
      taxSavings: 28500.04,
      subtotal: 309000.52,
    });
  });

  it('propage une erreur de validation du backend', () => {
    const error = vi.fn();

    service.calculate(input).subscribe({ error });

    const request = httpTestingController.expectOne((req) => req.url === apiUrl);

    request.flush(
      { code: 'invalidPurchasePrice' },
      {
        status: 400,
        statusText: 'Bad Request',
      },
    );

    expect(error).toHaveBeenCalledTimes(1);

    expect(error.mock.calls[0][0].status).toBe(400);
  });

  it('propage une période fiscale non prise en charge', () => {
    const error = vi.fn();

    service
      .calculate({
        ...input,
        referenceDate: '2027-01-01',
      })
      .subscribe({ error });

    const request = httpTestingController.expectOne((req) => req.url === apiUrl);

    request.flush(
      { code: 'unsupportedReferenceDate' },
      {
        status: 422,
        statusText: 'Unprocessable Entity',
      },
    );

    expect(error.mock.calls[0][0].status).toBe(422);
  });

  it('propage une indisponibilité du serveur', () => {
    const error = vi.fn();

    service.calculate(input).subscribe({ error });

    const request = httpTestingController.expectOne((req) => req.url === apiUrl);

    request.flush(null, {
      status: 503,
      statusText: 'Service Unavailable',
    });

    expect(error.mock.calls[0][0].status).toBe(503);
  });
});

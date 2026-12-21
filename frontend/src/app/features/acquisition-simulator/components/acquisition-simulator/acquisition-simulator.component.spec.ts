import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';

import { of, Subject, throwError } from 'rxjs';

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import { AcquisitionSimulationApiService } from '../../data-access/acquisition-simulation-api.service';

import type { AcquisitionSimulationResult } from '../../models/acquisition-simulation.model';

import { AcquisitionSimulatorComponent } from './acquisition-simulator.component';

describe('AcquisitionSimulatorComponent', () => {
  let fixture: ComponentFixture<AcquisitionSimulatorComponent>;
  let component: AcquisitionSimulatorComponent;

  const api = {
    calculate: vi.fn(),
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

  beforeEach(async () => {
    api.calculate.mockReset();
    api.calculate.mockReturnValue(of(result));

    await TestBed.configureTestingModule({
      imports: [AcquisitionSimulatorComponent],
      providers: [
        provideRouter([]),
        provideTranslateService({
          lang: 'fr',
          fallbackLang: 'fr',
        }),
        {
          provide: AcquisitionSimulationApiService,
          useValue: api,
        },
      ],
    }).compileComponents();

    vi.useFakeTimers();

    fixture = TestBed.createComponent(AcquisitionSimulatorComponent);

    component = fixture.componentInstance;

    component.referenceDate.set('2026-12-15');

    fixture.detectChanges();
    TestBed.tick();
  });

  afterEach(() => {
    fixture.destroy();
    vi.useRealTimers();
  });

  function configureSimulation(): void {
    component.setPrice('300000');
    component.setRegion('wallonia');
    component.eligibleForReducedRegime.set(true);

    TestBed.tick();
  }

  async function completeDelay(): Promise<void> {
    TestBed.tick();

    await vi.advanceTimersByTimeAsync(300);
  }

  it('crée le composant', () => {
    expect(component).toBeTruthy();
  });

  it('ne lance pas de simulation sans paramètres', async () => {
    await completeDelay();

    expect(api.calculate).not.toHaveBeenCalled();
    expect(component.result()).toBeNull();
  });

  it('refuse un prix invalide', async () => {
    component.setRegion('wallonia');
    component.setPrice('-500');

    await completeDelay();

    expect(component.priceValid()).toBe(false);
    expect(api.calculate).not.toHaveBeenCalled();
  });

  it('refuse une région inconnue', async () => {
    component.setPrice('300000');
    component.setRegion('unknown');

    await completeDelay();

    expect(component.region()).toBe('');
    expect(api.calculate).not.toHaveBeenCalled();
  });

  it('transmet les paramètres au backend', async () => {
    configureSimulation();

    await completeDelay();

    expect(api.calculate).toHaveBeenCalledWith({
      purchasePrice: 300000,
      region: 'wallonia',
      eligibleForReducedRegime: true,
      referenceDate: '2026-12-15',
    });
  });

  it('utilise le résultat retourné par le backend', async () => {
    configureSimulation();

    await completeDelay();

    expect(component.result()).toEqual(result);
    expect(component.loading()).toBe(false);
  });

  it('affiche un état de chargement', () => {
    configureSimulation();

    expect(component.loading()).toBe(true);
    expect(component.result()).toBeNull();
  });

  it('regroupe les modifications rapides', async () => {
    configureSimulation();

    component.setPrice('310000');
    TestBed.tick();

    component.setPrice('320000');

    await completeDelay();

    expect(api.calculate).toHaveBeenCalledTimes(1);

    expect(api.calculate).toHaveBeenCalledWith(
      expect.objectContaining({
        purchasePrice: 320000,
      }),
    );
  });

  it('masque un résultat devenu obsolète', async () => {
    configureSimulation();

    await completeDelay();

    expect(component.result()).not.toBeNull();

    component.setPrice('350000');

    expect(component.result()).toBeNull();
    expect(component.loading()).toBe(true);
  });

  it('ignore une ancienne réponse API', async () => {
    const first = new Subject<AcquisitionSimulationResult>();
    const second = new Subject<AcquisitionSimulationResult>();

    api.calculate.mockReturnValueOnce(first).mockReturnValueOnce(second);

    configureSimulation();

    await completeDelay();

    component.setPrice('350000');

    await completeDelay();

    first.next(result);

    expect(component.result()).toBeNull();

    const latestResult = {
      ...result,
      purchasePrice: 350000,
    };

    second.next(latestResult);

    expect(component.result()).toEqual(latestResult);
  });

  it('gère une période fiscale non prise en charge', async () => {
    api.calculate.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 422 })));

    configureSimulation();

    await completeDelay();

    expect(component.errorKey()).toBe('acquisitionSimulator.errors.unsupportedDate');

    expect(component.result()).toBeNull();
  });

  it('gère une indisponibilité du backend', async () => {
    api.calculate.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 503 })));

    configureSimulation();

    await completeDelay();

    expect(component.errorKey()).toBe('acquisitionSimulator.errors.unavailable');
  });

  it('permet de relancer une simulation après une erreur', async () => {
    api.calculate
      .mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 503 })))
      .mockReturnValueOnce(of(result));

    configureSimulation();

    await completeDelay();

    component.retry();

    await completeDelay();

    expect(api.calculate).toHaveBeenCalledTimes(2);
    expect(component.result()).toEqual(result);
    expect(component.errorKey()).toBeNull();
  });
});

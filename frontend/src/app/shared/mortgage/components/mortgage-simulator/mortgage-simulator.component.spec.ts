import { TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';
import { describe, it, expect, vi } from 'vitest';
import { MortgageSimulatorComponent } from './mortgage-simulator.component';
import { MortgageRatesApiService } from '../../data-access/mortgage-rates-api.service';

function setup() {
  const getRates = vi.fn().mockReturnValue(throwError(() => new Error('offline')));
  TestBed.configureTestingModule({ providers: [
    provideTranslateService({ lang: 'fr' }),
    { provide: MortgageRatesApiService, useValue: { getRates } },
  ] });
  const fixture = TestBed.createComponent(MortgageSimulatorComponent);
  fixture.componentRef.setInput('property', { title: 'Maison', price: 1095000 });
  const component = fixture.componentInstance;
  component.updateDownPayment(539565);
  component.selectDuration(30);
  return { component, getRates, fixture };
}

describe('Taux de démonstration', () => {
  it('calcule hors ligne et actualise la mensualité au changement de banque', () => {
    const { component, getRates, fixture } = setup();
    fixture.detectChanges();
    const select: HTMLSelectElement = fixture.nativeElement.querySelector('#mortgage-rate');
    expect(component.borrowedAmount()).toBe(555435);
    const first = component.simulation()!.monthlyPayment;
    expect(first).toBeGreaterThan(0);
    select.value = 'C';
    select.dispatchEvent(new Event('change'));
    expect(component.simulation()!.monthlyPayment).toBeGreaterThan(first);
    expect(getRates).not.toHaveBeenCalled();
    component.reset();
    expect(component.selectedRate()).toBe('A');
    expect(component.durationMonths()).toBe(300);
  });

  it('permet de revenir à la démo si la BCE est indisponible', () => {
    const { component, fixture, getRates } = setup();
    fixture.detectChanges();
    const root: HTMLElement = fixture.nativeElement;
    const select = root.querySelector<HTMLSelectElement>('#mortgage-rate')!;
    const choose = (id: string) => {
      select.value = id;
      select.dispatchEvent(new Event('change'));
      fixture.detectChanges();
    };
    expect(getRates).not.toHaveBeenCalled();
    expect(root.querySelector('.mortgage__alert--danger')).toBeNull();
    choose('ecb');
    expect(getRates).toHaveBeenCalledOnce();
    expect(root.querySelector('.mortgage__alert--danger')).not.toBeNull();
    expect(component.simulation()).toBeNull();
    choose('B');
    expect(root.querySelector('.mortgage__alert--danger')).toBeNull();
    expect(component.simulation()).not.toBeNull();
    component.reset();
    fixture.detectChanges();
    expect(select.value).toBe('A');
  });

  it('distingue la référence BCE des taux fictifs', () => {
    const { component, getRates } = setup();
    getRates.mockImplementation(() => of({ referenceRate: { annualRatePercent: 0 } }));
    component.selectRate('ecb');
    expect(component.simulation()!.monthlyPayment).toBe(1542.88);
    component.selectRate('A');
    expect(component.simulation()!.monthlyPayment).toBeGreaterThan(555435 / 360);
  });
});

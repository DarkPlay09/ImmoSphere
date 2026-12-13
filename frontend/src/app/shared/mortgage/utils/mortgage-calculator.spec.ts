import {
  calculateMortgage,
  isValidMortgageInput,
  toMonthlyInterestRate,
} from './mortgage-calculator';

import { MortgageSimulationInput } from '../models/mortgage-simulation.model';

describe('MortgageCalculator', () => {
  const input: MortgageSimulationInput = {
    propertyPrice: 300000,
    downPayment: 60000,
    durationMonths: 240,
    annualRatePercent: 3.67,
  };

  it('calcule le capital emprunté', () => {
    const result = calculateMortgage(input);

    expect(result?.borrowedAmount).toBe(240000);
  });

  it('calcule correctement un prêt à taux nul', () => {
    const result = calculateMortgage({
      ...input,
      annualRatePercent: 0,
    });

    expect(result?.monthlyPayment).toBe(1000);
    expect(result?.totalInterest).toBe(0);
    expect(result?.totalRepayment).toBe(240000);
  });

  it('convertit le taux annuel effectif en taux mensuel', () => {
    const monthlyRate = toMonthlyInterestRate(12.68250301319698);

    expect(monthlyRate).toBeCloseTo(0.01, 10);
  });

  it('calcule une mensualité constante connue', () => {
    const result = calculateMortgage({
      propertyPrice: 120000,
      downPayment: 0,
      durationMonths: 12,
      annualRatePercent: 12.68250301319698,
    });

    expect(result?.monthlyPayment).toBeCloseTo(10661.85, 2);
  });

  it('calcule les intérêts et le total remboursé', () => {
    const result = calculateMortgage(input);

    expect(result).not.toBeNull();

    expect(result!.totalInterest).toBeGreaterThan(0);

    expect(result!.totalRepayment).toBeCloseTo(result!.borrowedAmount + result!.totalInterest, 2);
  });

  it('calcule correctement la quotité', () => {
    const result = calculateMortgage(input);

    expect(result?.loanToValuePercent).toBe(80);
  });

  it('calcule les proportions du graphique', () => {
    const result = calculateMortgage(input);

    expect(result!.principalSharePercent + result!.interestSharePercent).toBeCloseTo(100, 1);
  });

  it('réduit la mensualité lorsque l’apport augmente', () => {
    const initial = calculateMortgage(input);

    const modified = calculateMortgage({
      ...input,
      downPayment: 100000,
    });

    expect(modified!.monthlyPayment).toBeLessThan(initial!.monthlyPayment);
  });

  it('réduit la mensualité lorsque la durée augmente', () => {
    const initial = calculateMortgage(input);

    const modified = calculateMortgage({
      ...input,
      durationMonths: 300,
    });

    expect(modified!.monthlyPayment).toBeLessThan(initial!.monthlyPayment);
  });

  it('augmente les intérêts lorsque la durée augmente', () => {
    const initial = calculateMortgage(input);

    const modified = calculateMortgage({
      ...input,
      durationMonths: 300,
    });

    expect(modified!.totalInterest).toBeGreaterThan(initial!.totalInterest);
  });

  it('augmente la mensualité lorsque le taux augmente', () => {
    const initial = calculateMortgage(input);

    const modified = calculateMortgage({
      ...input,
      annualRatePercent: 5,
    });

    expect(modified!.monthlyPayment).toBeGreaterThan(initial!.monthlyPayment);
  });

  it('accepte un apport égal au prix du bien', () => {
    const result = calculateMortgage({
      ...input,
      downPayment: input.propertyPrice,
    });

    expect(result?.borrowedAmount).toBe(0);
    expect(result?.monthlyPayment).toBe(0);
    expect(result?.totalInterest).toBe(0);
    expect(result?.totalRepayment).toBe(0);
    expect(result?.principalSharePercent).toBe(0);
    expect(result?.interestSharePercent).toBe(0);
  });

  it.each([
    { propertyPrice: 0 },
    { propertyPrice: -100000 },
    { downPayment: -1000 },
    { downPayment: 400000 },
    { durationMonths: 0 },
    { durationMonths: -12 },
    { durationMonths: 12.5 },
    { durationMonths: 361 },
    { annualRatePercent: -1 },
    { annualRatePercent: Number.NaN },
    { annualRatePercent: Number.POSITIVE_INFINITY },
    { propertyPrice: Number.NaN },
    { downPayment: Number.POSITIVE_INFINITY },
  ])('refuse les paramètres invalides %o', (overrides) => {
    const invalidInput = {
      ...input,
      ...overrides,
    };

    expect(isValidMortgageInput(invalidInput)).toBe(false);
    expect(calculateMortgage(invalidInput)).toBeNull();
  });
});

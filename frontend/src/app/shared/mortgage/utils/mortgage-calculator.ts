import {
  MortgageSimulationInput,
  MortgageSimulationResult,
} from '../models/mortgage-simulation.model';

export const MIN_MORTGAGE_DURATION_MONTHS = 1;
export const MAX_MORTGAGE_DURATION_MONTHS = 360;

/**
 * Vérifie les paramètres nécessaires au calcul.
 */
export function isValidMortgageInput(input: MortgageSimulationInput): boolean {
  const { propertyPrice, downPayment, durationMonths, annualRatePercent } = input;

  return (
    Number.isFinite(propertyPrice) &&
    propertyPrice > 0 &&
    Number.isFinite(downPayment) &&
    downPayment >= 0 &&
    downPayment <= propertyPrice &&
    Number.isInteger(durationMonths) &&
    durationMonths >= MIN_MORTGAGE_DURATION_MONTHS &&
    durationMonths <= MAX_MORTGAGE_DURATION_MONTHS &&
    Number.isFinite(annualRatePercent) &&
    annualRatePercent >= 0
  );
}

/**
 * Convertit un taux annuel effectif exprimé en pourcentage
 * en taux mensuel équivalent.
 */
export function toMonthlyInterestRate(annualRatePercent: number): number {
  return Math.expm1(Math.log1p(annualRatePercent / 100) / 12);
}

/**
 * Calcule une simulation de crédit hypothécaire.
 *
 * Retourne null lorsque les paramètres sont invalides
 * ou que le résultat ne peut pas être représenté.
 */
export function calculateMortgage(input: MortgageSimulationInput): MortgageSimulationResult | null {
  if (!isValidMortgageInput(input)) {
    return null;
  }

  const { propertyPrice, downPayment, durationMonths, annualRatePercent } = input;

  const borrowedAmount = roundMoney(propertyPrice - downPayment);

  const monthlyRate = toMonthlyInterestRate(annualRatePercent);

  // Calcul de la mensualité sans arrondi intermédiaire.
  const monthlyPayment =
    monthlyRate === 0
      ? borrowedAmount / durationMonths
      : (borrowedAmount * monthlyRate) / -Math.expm1(-durationMonths * Math.log1p(monthlyRate));

  const totalRepayment = monthlyPayment * durationMonths;

  const totalInterest = Math.max(0, totalRepayment - borrowedAmount);

  if (
    !Number.isFinite(monthlyPayment) ||
    !Number.isFinite(totalRepayment) ||
    !Number.isFinite(totalInterest)
  ) {
    return null;
  }

  const loanToValuePercent = (borrowedAmount / propertyPrice) * 100;

  const principalSharePercent = totalRepayment > 0 ? (borrowedAmount / totalRepayment) * 100 : 0;

  const interestSharePercent = totalRepayment > 0 ? (totalInterest / totalRepayment) * 100 : 0;

  return {
    borrowedAmount,
    monthlyPayment: roundMoney(monthlyPayment),
    totalInterest: roundMoney(totalInterest),
    totalRepayment: roundMoney(totalRepayment),
    loanToValuePercent: roundMoney(loanToValuePercent),
    principalSharePercent: roundMoney(principalSharePercent),
    interestSharePercent: roundMoney(interestSharePercent),
  };
}

/**
 * Arrondit une valeur à deux décimales.
 */
function roundMoney(value: number): number {
  return Math.round(value * 100) / 100;
}

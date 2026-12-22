/**
 * Paramètres nécessaires à une simulation de crédit.
 */
export interface MortgageSimulationInput {
  propertyPrice: number;
  downPayment: number;
  durationMonths: number;
  annualRatePercent: number;
}

/**
 * Résultat d'une simulation de crédit amortissable
 * à mensualités constantes.
 */
export interface MortgageSimulationResult {
  borrowedAmount: number;
  monthlyPayment: number;
  totalInterest: number;
  totalRepayment: number;
  loanToValuePercent: number;
  principalSharePercent: number;
  interestSharePercent: number;
}

/**
 * Taux hypothécaire de référence fourni par la BCE.
 */
export interface MortgageReferenceRate {
  annualRatePercent: number;
  referenceMonth: string;
  source: string;
  sourceUrl: string;
  retrievedAt: string;
  initialFixationOverYears: number;
  refreshUnavailable: boolean;
}

/**
 * Réponse de GET /api/mortgage-rates.
 */
export interface MortgageRatesResponse {
  referenceRate: MortgageReferenceRate;
}

export type BelgianRegion = 'wallonia' | 'brussels' | 'flanders';

export interface AcquisitionSimulationInput {
  purchasePrice: number;
  region: BelgianRegion;
  eligibleForReducedRegime: boolean;
  referenceDate: string;
}

export interface AcquisitionSimulationResult {
  purchasePrice: number;
  region: BelgianRegion;
  registrationRate: number;
  standardRate: number;
  taxableAmount: number;
  allowance: number;
  registrationFees: number;
  standardRegistrationFees: number;
  taxSavings: number;
  subtotal: number;
  referenceDate: string;
  rulesVerifiedUntil: string;
  sourceUrls: string[];
}

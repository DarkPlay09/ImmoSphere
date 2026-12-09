export interface PropertyPosition {
  readonly latitude: number;

  readonly longitude: number;
}

export type PropertyLocationPrecision = 'exact' | 'confidential' | 'approximate';

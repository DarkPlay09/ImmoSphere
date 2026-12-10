export type PropertySearchFeatureId =
  | 'bedrooms'
  | 'bathrooms'
  | 'area'
  | 'garage'
  | 'parking'
  | 'garden'
  | 'terrace'
  | 'balcony'
  | 'elevator'
  | 'pool';

export interface PropertySearchFeature {
  readonly id: PropertySearchFeatureId;

  readonly icon: string;

  readonly labelKey: string;

  readonly params?: Readonly<Record<string, number>>;

  readonly highlighted: boolean;
}

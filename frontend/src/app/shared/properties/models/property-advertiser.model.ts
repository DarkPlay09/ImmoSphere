export type PropertyAdvertiserKind = 'private' | 'agency';

export interface PropertyAdvertiser {
  readonly kind: PropertyAdvertiserKind;

  readonly name: string | null;

  readonly agencyId: number | null;
}

// ==========================================
// RÉSUMÉ DU BIEN IMMOBILIER
// ==========================================

export interface NotaryPropertySummary {
  id: string;

  title: string;

  city: string;

  postalCode: string | null;

  locationLabel: string | null;

  imageUrl: string | null;

  price: number | null;
}

import type { UiTone } from '../../../shared/ui/ui-tone.model';

// ==========================================
// CARACTÉRISTIQUES DU BIEN
// ==========================================

export interface NotaryCasePropertyInformation {
  propertyTypeLabel: string | null;

  actNatureLabel: string | null;

  agreedPrice: number | null;

  livingArea: number | null;

  bedrooms: number | null;

  bathrooms: number | null;

  toilets: number | null;

  totalFloors: number | null;

  terraceArea: number | null;

  constructionYear: number | null;

  availabilityLabel: string | null;

  parkingLabel: string | null;

  conditionLabel: string | null;

  description: string | null;

  equipment: readonly string[] | null;

  secondaryImageUrl: string | null;

  secondaryImageCaption: string | null;

  publicListingId: string | null;
}

// ==========================================
// NOTAIRE INSTRUMENTANT
// ==========================================

export interface NotaryCaseActingNotary {
  name: string;

  avatarUrl: string | null;
}

// ==========================================
// AGENCE IMMOBILIÈRE PARTENAIRE
// ==========================================

export interface NotaryCasePartnerAgency {
  name: string;

  agentName: string | null;
}

// ==========================================
// STATUT DU DOSSIER NOTARIAL
// ==========================================

export interface NotaryCaseLegalStatus {
  label: string;

  tone: UiTone;
}

// ==========================================
// PROGRESSION DE L'ACTE
// ==========================================

export interface NotaryCaseActProgress {
  percentage: number | null;

  nextStepLabel: string | null;
}

// ==========================================
// INFORMATIONS NOTARIALES
// ==========================================

export interface NotaryCaseLegalInformation {
  internalReference: string | null;

  openedAt: string | null;

  actingNotary: NotaryCaseActingNotary | null;

  partnerAgency: NotaryCasePartnerAgency | null;

  status: NotaryCaseLegalStatus | null;

  progress: NotaryCaseActProgress | null;
}

// ==========================================
// DONNÉES DE L'ONGLET INFORMATIONS
// ==========================================

export interface NotaryCaseInformation {
  property: NotaryCasePropertyInformation | null;

  legal: NotaryCaseLegalInformation | null;
}

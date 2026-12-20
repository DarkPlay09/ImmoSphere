/** Agence de l'agent connecté, telle que la page « Informations de l'agence » l'affiche. */
export interface AgencyMemberAgency {
  id: number;
  name: string;
  /** Numéro IPI de l'agence (et non de l'agent). */
  ipiNumber: string | null;
  logoUrl: string | null;
}

/** Chiffres de l'agent connecté ; `averageRating` vaut `null` sans avis noté. */
export interface AgencyMemberStats {
  activeListings: number;
  visitsThisMonth: number;
  averageRating: number | null;
  reviewCount: number;
}

/** Profil de l'agent connecté dans l'espace agence (`GET /api/gestion/agence/mon-profil`, US 26.10). */
export interface AgencyMemberProfile {
  givenName: string;
  name: string;
  email: string;
  emailVerified: boolean;
  /** Seul numéro de téléphone du modèle. */
  phoneNumber: string | null;
  photoUrl: string | null;
  isManager: boolean;
  enterpriseNumber?: string | null;
  approvalNumber?: string | null;
  agency: AgencyMemberAgency;
  stats: AgencyMemberStats;
}

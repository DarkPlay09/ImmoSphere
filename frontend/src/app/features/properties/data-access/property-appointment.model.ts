// ==========================================
// DISPONIBILITÉS D'UN BIEN
// ==========================================

export interface CreneauVisiteResponseDto {
  id: number;
  date: string;
  heure: string;
  dureeMinutes: number;
}

// ==========================================
// CRÉATION D'UN RENDEZ-VOUS
// ==========================================

export interface CreationRendezVousRequestDto {
  bienId: number;
  disponibiliteId: number;
}

export interface CreationRendezVousResponseDto {
  id: number;
  statut: string;
}

// ==========================================
// CONSULTATION DES RENDEZ-VOUS
// ==========================================

export interface RendezVousResponseDto {
  id: number;
  bienId: number | null;
  titreBien: string | null;
  disponibiliteId: number | null;
  dateHeureUtc: string;
  dureeMinutes: number | null;
  statut: string | null;
  prenomDemandeur: string | null;
  nomDemandeur: string | null;
}

// ==========================================
// ERREURS RETOURNÉES PAR L'API
// ==========================================

export interface RendezVousErrorResponse {
  code: string;
  message: string;
}

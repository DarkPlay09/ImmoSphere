// ==========================================
// IDENTITÉ DU CLIENT
// ==========================================

export interface NotaryClientIdentity {
  id: string;

  firstName: string;

  lastName: string;

  avatarUrl: string | null;
}

// ==========================================
// CLIENT ASSOCIÉ AU NOTAIRE
// ==========================================

export interface NotaryClientSummary extends NotaryClientIdentity {
  associatedCaseCount: number;
}

// ==========================================
// COORDONNÉES COMMUNES
// ==========================================

export interface NotaryCasePartyContact {
  name: string;

  avatarUrl: string | null;

  email: string | null;

  phone: string | null;
}

// ==========================================
// CLIENT
// ==========================================

export interface NotaryCaseClientParty extends NotaryCasePartyContact {
  clientId: string | null;

  civilStatusLabel: string | null;

  legalAddress: string | null;

  legalLanguageLabel: string | null;

  nationalRegisterVerified: boolean | null;

  isPrincipalBuyer: boolean | null;

  isMandant: boolean | null;
}

// ==========================================
// PROPRIÉTAIRE
// ==========================================

export interface NotaryCaseOwnerParty extends NotaryCasePartyContact {
  ownershipLabel: string | null;

  representedByNotary: boolean | null;

  isSeller: boolean | null;

  isTransferringParty: boolean | null;

  notaryName: string | null;

  notaryOfficeLabel: string | null;

  coordinationLabel: string | null;
}

// ==========================================
// AGENCE IMMOBILIÈRE
// ==========================================

export interface NotaryCaseAgencyParty extends NotaryCasePartyContact {
  publicAgencyId: string | null;

  agentName: string | null;

  ipiNumber: string | null;

  ipiVerified: boolean | null;

  mandateLabel: string | null;

  exclusiveMandate: boolean | null;

  officeAddress: string | null;
}

// ==========================================
// PARTIES IMPLIQUÉES DANS LE DOSSIER
// ==========================================

export interface NotaryCaseParties {
  client: NotaryCaseClientParty | null;

  owner: NotaryCaseOwnerParty | null;

  agency: NotaryCaseAgencyParty | null;
}

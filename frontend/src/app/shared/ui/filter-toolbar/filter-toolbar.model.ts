// ==========================================
// OPTION DE FILTRAGE OU DE TRI
// ==========================================

export interface FilterToolbarOption {
  value: string;

  labelKey: string;
}

// ==========================================
// CONFIGURATION D'UNE LISTE DÉROULANTE
// ==========================================

export interface FilterToolbarSelect {
  id: string;

  labelKey: string;

  value: string | null;

  options: readonly FilterToolbarOption[];
}

// ==========================================
// ÉVÉNEMENT DE MODIFICATION
// ==========================================

export interface FilterToolbarChange {
  id: string;

  value: string;
}

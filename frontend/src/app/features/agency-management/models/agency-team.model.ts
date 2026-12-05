/** Codes stables du rôle d'un agent, renvoyés par l'API (`GET /api/gestion/agence/equipe`). */
export const AGENCY_TEAM_ROLES = ['AGENT_GESTIONNAIRE', 'AGENT_IMMOBILIER'] as const;

export type AgencyTeamRole = (typeof AGENCY_TEAM_ROLES)[number];

/** `EN_ATTENTE` : l'agent n'a pas encore confirmé l'e-mail de son compte. */
export type AgencyTeamMemberStatus = 'ACTIF' | 'EN_ATTENTE';

/** Agent de l'équipe, vu par le gestionnaire de la même agence (contacts professionnels seulement). */
export interface AgencyTeamMember {
  id: number;
  firstName: string;
  lastName: string;
  photoUrl: string | null;
  role: AgencyTeamRole;
  email: string | null;
  phone: string | null;
  assignedPropertiesCount: number;
  status: AgencyTeamMemberStatus;
}

/** Recherche (nom, prénom ou e-mail) et filtre de rôle ; `null` pour « Tous les rôles ». */
export interface AgencyTeamFilters {
  query: string;
  role: AgencyTeamRole | null;
}

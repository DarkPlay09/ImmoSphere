import { AgencyTeamRole } from './agency-team.model';

/**
 * Situation d'un professionnel par rapport à l'agence du gestionnaire (`GET /api/gestion/agence/equipe/candidat`).
 * `AUTRE_AGENCE` ne nomme jamais l'autre agence.
 */
export type AgencyCandidateStatus = 'AUCUNE_AGENCE' | 'DEJA_DANS_VOTRE_AGENCE' | 'AUTRE_AGENCE';

/** Professionnel trouvé par son adresse e-mail exacte. */
export interface AgencyTeamCandidate {
  id: number;
  firstName: string;
  lastName: string;
  email: string;
  role: AgencyTeamRole;
  status: AgencyCandidateStatus;
}

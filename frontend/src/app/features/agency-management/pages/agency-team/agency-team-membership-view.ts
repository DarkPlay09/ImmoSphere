import { apiErrorCode } from '../../forms/agency-api-errors';
import { commonErrorKey } from '../../components/agency-add-agent-dialog/agency-add-agent-view';
import { AgencyTeamMember } from '../../models/agency-team.model';

/** Codes 409 du retrait qui ont leur propre message. */
const REMOVE_CONFLICT_CODES = ['LAST_MANAGER_CANNOT_BE_REMOVED', 'CANNOT_REMOVE_SELF', 'AGENT_HAS_LISTINGS'];
/** Codes 409/403 du retrait du rôle de gestionnaire (N4 / D1). */
const DEMOTE_CONFLICT_CODES = ['AGENCE_LAST_MANAGER', 'CANNOT_REMOVE_SELF', 'AGENT_NOT_MANAGER', 'AGENT_NOT_IN_AGENCY'];

/** Vrai pour la ligne de l'utilisateur connecté (comparaison d'e-mail sans casse) : il ne peut pas se retirer. */
export function isCurrentUser(member: AgencyTeamMember, currentEmail: string | null | undefined): boolean {
  return !!member.email && !!currentEmail && member.email.toLowerCase() === currentEmail.toLowerCase();
}

/** Nombre d'annonces en cours à réattribuer avant de pouvoir retirer l'agent. */
export function listingsToReassignCount(member: AgencyTeamMember | null): number {
  return member && member.assignedPropertiesCount > 0 ? member.assignedPropertiesCount : 0;
}

/** Clé du message de réattribution au singulier ou au pluriel ; `null` sans annonce en cours. */
export function reassignmentMessageKey(count: number): string | null {
  if (count <= 0) {
    return null;
  }
  return count === 1
    ? 'agencyManagement.removeAgent.reassignmentRequired.one'
    : 'agencyManagement.removeAgent.reassignmentRequired.other';
}

/** Message d'un échec de retrait : règle de l'équipe (409), agent déjà parti (404), sinon erreur commune. */
export function removeErrorKey(error: unknown): string {
  const code = apiErrorCode(error);
  if (code !== null && REMOVE_CONFLICT_CODES.includes(code)) {
    return `agencyManagement.removeAgent.errors.${code}`;
  }
  if (code === 'AGENT_NOT_FOUND') {
    return 'agencyManagement.removeAgent.errors.AGENT_NOT_FOUND';
  }
  return commonErrorKey(error);
}

/** Message d'un échec de retrait du rôle de gestionnaire (N4 / D1). */
export function demoteErrorKey(error: unknown): string {
  const code = apiErrorCode(error);
  if (code !== null && DEMOTE_CONFLICT_CODES.includes(code)) {
    return `agencyManagement.demoteManager.errors.${code}`;
  }
  if (code === 'AGENT_NOT_FOUND') {
    return 'agencyManagement.demoteManager.errors.AGENT_NOT_FOUND';
  }
  return commonErrorKey(error);
}

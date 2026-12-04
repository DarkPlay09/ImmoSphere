import { HttpErrorResponse } from '@angular/common/http';

import { getMonogram } from '../../../../shared/utils/profile-initials';
import { apiErrorCode } from '../../forms/agency-api-errors';
import { AgencyTeamFilters, AgencyTeamMember } from '../../models/agency-team.model';

const TEAM_KEYS = 'agencyManagement.team';

/** Nom affiché d'un agent : « Prénom Nom ». */
export function memberFullName(member: AgencyTeamMember): string {
  return `${member.firstName} ${member.lastName}`.trim();
}

/** Initiales des deux premiers mots qui contiennent des lettres (même calcul que le monogramme de l'agence). */
export function memberInitials(member: AgencyTeamMember): string {
  return getMonogram(memberFullName(member));
}

/** Clé du nombre de biens attribués : 0, 1 et plusieurs ont chacun leur libellé (« 0 bien » mais « 0 properties »). */
export function propertiesCountKey(count: number): string {
  const form = count === 0 ? 'zero' : count === 1 ? 'one' : 'other';
  return `${TEAM_KEYS}.properties.${form}`;
}

/** Message de l'état vide : aucune équipe, ou aucun résultat pour la recherche et le filtre en cours. */
export function emptyStateKeys(filters: AgencyTeamFilters): { title: string; description: string } {
  const filtered = filters.query.trim() !== '' || filters.role !== null;
  const state = filtered ? 'noResult' : 'empty';
  return { title: `${TEAM_KEYS}.${state}.title`, description: `${TEAM_KEYS}.${state}.description` };
}

/** Message d'un échec de chargement : code de l'espace de gestion traduit, sinon réseau ou serveur. */
export function loadErrorKey(error: unknown): string {
  const code = apiErrorCode(error);
  if (code?.startsWith('AGENCE_')) {
    return `agencyManagement.errors.${code}`;
  }
  const offline = error instanceof HttpErrorResponse && error.status === 0;
  return `${TEAM_KEYS}.errors.${offline ? 'network' : 'load'}`;
}

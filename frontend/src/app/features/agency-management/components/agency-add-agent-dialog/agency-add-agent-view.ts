import { HttpErrorResponse } from '@angular/common/http';

import { apiErrorCode } from '../../forms/agency-api-errors';
import { AgencyCandidateStatus, AgencyTeamCandidate } from '../../models/agency-team-membership.model';

const KEYS = 'agencyManagement.addAgent';

/** Longueur maximale d'une adresse e-mail, comme côté serveur (RFC 5321). */
export const MAX_EMAIL_LENGTH = 254;

/** Forme minimale d'une adresse complète : la validation exacte reste celle du serveur. */
const EMAIL_PATTERN = /^[^\s@<>]+@[^\s@<>]+\.[^\s@<>]+$/;

/** Codes 409 de l'ajout qui ont leur propre message. */
const ADD_CONFLICT_CODES = ['AGENT_ALREADY_IN_YOUR_AGENCY', 'AGENT_ALREADY_IN_ANOTHER_AGENCY'];

/** État de la recherche du professionnel dans la fenêtre « Ajouter un agent ». */
export type CandidateSearchState =
  | { kind: 'idle' }
  | { kind: 'invalid' }
  | { kind: 'loading' }
  | { kind: 'found'; candidate: AgencyTeamCandidate }
  | { kind: 'notFound' }
  | { kind: 'error'; messageKey: string };

/** Vrai si le texte saisi ressemble à une adresse complète : la recherche peut partir. */
export function isSearchableEmail(text: string): boolean {
  const email = text.trim();
  return email.length <= MAX_EMAIL_LENGTH && EMAIL_PATTERN.test(email);
}

/** État à afficher avant d'interroger l'API : vide, invalide, ou chargement d'une adresse complète. */
export function stateBeforeSearch(text: string): CandidateSearchState {
  if (text.trim() === '') {
    return { kind: 'idle' };
  }
  return isSearchableEmail(text) ? { kind: 'loading' } : { kind: 'invalid' };
}

/** Échec de la recherche : « aucun professionnel » (404), adresse refusée (400), ou erreur à réessayer. */
export function searchFailureState(error: unknown): CandidateSearchState {
  const code = apiErrorCode(error);
  if (code === 'AGENT_NOT_FOUND') {
    return { kind: 'notFound' };
  }
  if (code === 'AGENT_EMAIL_INVALID') {
    return { kind: 'invalid' };
  }
  return { kind: 'error', messageKey: commonErrorKey(error) };
}

/** Seul un professionnel sans agence peut être ajouté. */
export function canBeAdded(candidate: AgencyTeamCandidate): boolean {
  return candidate.status === 'AUCUNE_AGENCE';
}

export function candidateStatusKey(status: AgencyCandidateStatus): string {
  return `${KEYS}.result.status.${status}`;
}

/** Explication affichée sous la carte d'un professionnel qui ne peut pas être ajouté. */
export function candidateBlockedKey(status: AgencyCandidateStatus): string | null {
  return status === 'AUCUNE_AGENCE' ? null : `${KEYS}.result.blocked.${status}`;
}

/** Message d'un échec d'ajout : conflit (déjà rattaché, y compris par une course), sinon erreur commune. */
export function addErrorKey(error: unknown): string {
  const code = apiErrorCode(error);
  if (code !== null && ADD_CONFLICT_CODES.includes(code)) {
    return `${KEYS}.errors.${code}`;
  }
  if (code === 'AGENT_NOT_FOUND') {
    return `${KEYS}.noResult`;
  }
  return commonErrorKey(error);
}

/** Erreur réseau, erreur d'accès de l'espace de gestion, ou erreur du serveur. */
export function commonErrorKey(error: unknown): string {
  if (error instanceof HttpErrorResponse && error.status === 0) {
    return 'agencyManagement.errors.network';
  }
  const code = apiErrorCode(error);
  return code?.startsWith('AGENCE_') ? `agencyManagement.errors.${code}` : `${KEYS}.errors.server`;
}

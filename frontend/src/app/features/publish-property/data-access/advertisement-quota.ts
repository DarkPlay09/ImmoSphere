import { HttpErrorResponse } from '@angular/common/http';

/** Code renvoyé par l'API quand la limite d'annonces est atteinte (A2). */
export const ADVERTISEMENT_QUOTA_REACHED = 'advertisement_quota_reached';

/** Code renvoyé par l'API lorsqu'une fonctionnalité est réservée à Premium (A4). */
export const PREMIUM_REQUIRED = 'PREMIUM_REQUIRED';

export interface QuotaReachedInfo {
  limit: number;
  current: number | null;
}

export interface RoleSubscriptionGuidance {
  messageKey: string;
  actionRoute: string | null;
  actionLabelKey: string | null;
}

/** Détail du quota atteint d'après une réponse 409 de l'API ; `null` pour toute autre erreur. */
export function advertisementQuotaInfo(error: unknown): QuotaReachedInfo | null {
  if (!(error instanceof HttpErrorResponse) || error.status !== 409) {
    return null;
  }
  const body = error.error as { code?: unknown; limite?: unknown; actuel?: unknown } | null;
  if (body?.code !== ADVERTISEMENT_QUOTA_REACHED || typeof body.limite !== 'number') {
    return null;
  }
  return {
    limit: body.limite,
    current: typeof body.actuel === 'number' ? body.actuel : null,
  };
}

/** Limite atteinte d'après une réponse 409 de l'API ; `null` pour toute autre erreur. */
export function advertisementQuotaLimit(error: unknown): number | null {
  return advertisementQuotaInfo(error)?.limit ?? null;
}

/** Indique si une erreur HTTP provient d'un refus Premium (403 PREMIUM_REQUIRED). */
export function isPremiumRequiredError(error: unknown): boolean {
  if (!(error instanceof HttpErrorResponse) || error.status !== 403) {
    return false;
  }
  const body = error.error as { code?: unknown } | null;
  return body?.code === PREMIUM_REQUIRED;
}

/**
 * Message et lien d'abonnement adaptés au rôle de l'utilisateur (A2 / A4) :
 * - gestionnaire → page Abonnement de l'agence (`/agency/subscription`) ;
 * - agent simple → invitation à contacter le gestionnaire (pas d'accès à `/agency/subscription`) ;
 * - particulier → page Abonnement de son espace personnel (`/account/subscription`).
 */
export function quotaFeedbackForRole(
  role: string | null | undefined,
  baseKey = 'publishProperty.publicationStep.states',
): RoleSubscriptionGuidance {
  if (role === 'Agent gestionnaire') {
    return {
      messageKey: `${baseKey}.quotaReachedManager`,
      actionRoute: '/agency/subscription',
      actionLabelKey: 'publishProperty.publicationStep.actions.manageSubscription',
    };
  }
  if (role === 'Agent immobilier') {
    return {
      messageKey: `${baseKey}.quotaReachedAgent`,
      actionRoute: null,
      actionLabelKey: null,
    };
  }
  return {
    messageKey: `${baseKey}.quotaReachedOwner`,
    actionRoute: '/account/subscription',
    actionLabelKey: 'publishProperty.publicationStep.actions.upgradePremium',
  };
}

/** Message et lien de redirection lorsque la modification d'images par IA est verrouillée (A4). */
export function aiLockGuidanceForRole(role: string | null | undefined): RoleSubscriptionGuidance {
  if (role === 'Agent gestionnaire') {
    return {
      messageKey: 'publishProperty.photoEditor.premiumLockedManager',
      actionRoute: '/agency/subscription',
      actionLabelKey: 'publishProperty.publicationStep.actions.manageSubscription',
    };
  }
  if (role === 'Agent immobilier') {
    return {
      messageKey: 'publishProperty.photoEditor.premiumLockedAgent',
      actionRoute: null,
      actionLabelKey: null,
    };
  }
  return {
    messageKey: 'publishProperty.photoEditor.premiumLockedOwner',
    actionRoute: '/account/subscription',
    actionLabelKey: 'publishProperty.publicationStep.actions.upgradePremium',
  };
}

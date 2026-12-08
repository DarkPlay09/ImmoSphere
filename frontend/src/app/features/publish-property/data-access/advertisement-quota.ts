import { HttpErrorResponse } from '@angular/common/http';

/** Code renvoyé par l'API quand la limite d'annonces de la formule (ou du particulier) est atteinte. */
export const ADVERTISEMENT_QUOTA_REACHED = 'advertisement_quota_reached';

/** Limite atteinte d'après une réponse 409 de l'API ; `null` pour toute autre erreur. */
export function advertisementQuotaLimit(error: unknown): number | null {
  if (!(error instanceof HttpErrorResponse) || error.status !== 409) {
    return null;
  }
  const body = error.error as { code?: unknown; limite?: unknown } | null;
  return body?.code === ADVERTISEMENT_QUOTA_REACHED && typeof body.limite === 'number' ? body.limite : null;
}

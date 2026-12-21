import { Router } from '@angular/router';

export const PUBLICATION_STEPS = ['property', 'location', 'features', 'presentation', 'price'] as const;
export type PublicationStep = (typeof PUBLICATION_STEPS)[number];

const routes: Record<Exclude<PublicationStep, 'property'>, string> = {
  location: 'localisation',
  features: 'caracteristiques',
  presentation: 'presentation',
  price: 'publication',
};

export function navigateToPublicationStep(router: Router, draftId: number, step: PublicationStep): void {
  if (step === 'property') {
    void router.navigate(['/publier-un-bien'], { queryParams: { draftId } });
  } else {
    void router.navigate(['/publier-un-bien', draftId, routes[step]]);
  }
}

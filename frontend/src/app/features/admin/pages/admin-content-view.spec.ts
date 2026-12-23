import { HttpErrorResponse } from '@angular/common/http';

import { withBadgeCounts, ADMIN_NAVIGATION_SECTIONS } from '../../../layout/admin-layout/admin-navigation';
import {
  adminContentErrorKey,
  emptyFaqForm,
  extractProRequestDecision,
  faqFormErrorKey,
  faqPayloadFromForm,
  filledLanguages,
  isTermsFormPublishable,
  proRequestDisplayReference,
} from './admin-content-view';

describe('admin-content-view helpers', () => {
  it('traduit les codes stables de l’API en clés de traduction', () => {
    const err = (code: string, status = 400) => new HttpErrorResponse({ status, error: { code } });

    expect(adminContentErrorKey(err('PRO_REQUEST_ALREADY_PROCESSED', 409))).toBe(
      'admin.proRequests.errors.alreadyProcessed',
    );
    expect(adminContentErrorKey(err('AGENCY_CREATION_CONFLICT', 409))).toBe(
      'admin.proRequests.errors.agencyCreationConflict',
    );
    expect(adminContentErrorKey(err('REJECTION_REASON_REQUIRED'))).toBe('admin.proRequests.errors.reasonRequired');
    expect(adminContentErrorKey(err('FAQ_TRANSLATION_INCOMPLETE'))).toBe('admin.faq.errors.translationIncomplete');
    expect(adminContentErrorKey(err('TERMS_NO_DRAFT', 409))).toBe('admin.terms.errors.noDraft');
    expect(adminContentErrorKey(new HttpErrorResponse({ status: 403 }))).toBe('admin.errors.forbidden');
    expect(adminContentErrorKey(new Error('réseau'))).toBe('admin.errors.actionFailed');
  });

  it('extrait la décision enregistrée d’un conflit 409 et formate les références', () => {
    const conflict = new HttpErrorResponse({
      status: 409,
      error: {
        code: 'PRO_REQUEST_ALREADY_PROCESSED',
        decision: { statut: 'refusee', motif: 'Incomplet', dateDecisionUtc: '2026-12-09T09:00:00Z' },
      },
    });
    expect(extractProRequestDecision(conflict)).toEqual({
      statut: 'refusee',
      motif: 'Incomplet',
      dateDecisionUtc: '2026-12-09T09:00:00Z',
    });
    expect(extractProRequestDecision(new HttpErrorResponse({ status: 409, error: {} }))).toBeNull();

    expect(proRequestDisplayReference({ type: 'agence', reference: '12' })).toBe('AG-0012');
    expect(
      proRequestDisplayReference({ type: 'notaire', reference: '1a2b3c4d-5e6f-7890-abcd-ef1234567890' }),
    ).toBe('NO-1A2B3C4D');
  });

  it('valide la saisie multilingue de la FAQ et exclut les langues vides', () => {
    const form = emptyFaqForm();
    expect(faqFormErrorKey(form)).toBe('admin.faq.errors.frenchRequired');

    form.textes.fr = { question: ' Question ? ', reponse: ' Réponse. ' };
    form.textes.en = { question: 'Question?', reponse: '' };
    expect(faqFormErrorKey(form)).toBe('admin.faq.errors.translationIncomplete');

    form.textes.en = { question: 'Question?', reponse: 'Answer.' };
    expect(faqFormErrorKey(form)).toBeNull();

    const payload = faqPayloadFromForm({ categorie: 'recherche', textes: form.textes });
    expect(payload.categorie).toBe('recherche');
    expect(Object.keys(payload.textes)).toEqual(['fr', 'en']);
    expect(filledLanguages(payload.textes)).toEqual(['fr', 'en']);
  });

  it('vérifie la publiabilité des conditions et applique les compteurs sur les badges du menu', () => {
    expect(isTermsFormPublishable({ fr: '   ', nl: 'Tekst', de: '', en: '' })).toBe(false);
    expect(isTermsFormPublishable({ fr: 'Texte', nl: '', de: '', en: '' })).toBe(true);

    const sections = withBadgeCounts(ADMIN_NAVIGATION_SECTIONS, {
      demandesPro: 3,
      utilisateursSignales: 0,
      annoncesSignalees: 2,
      avisSignales: 1,
    });
    const links = sections.flatMap((s) => s.links);
    expect(links.find((l) => l.id === 'pro-requests')?.count).toBe(3);
    expect(links.find((l) => l.id === 'users')?.count).toBeNull();
    expect(links.find((l) => l.id === 'listings')?.count).toBe(2);
    expect(links.find((l) => l.id === 'reported-listings')).toBeUndefined();
    expect(links.find((l) => l.id === 'reported-reviews')?.count).toBe(1);
  });
});

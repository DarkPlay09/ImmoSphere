import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of } from 'rxjs';

import { AdminContentApiService } from '../../data-access/admin-content-api.service';
import type { TermsState } from '../../models/admin-content.model';
import { AdminTermsPageComponent } from './admin-terms-page.component';

const INITIAL_STATE: TermsState = {
  publiee: {
    id: 1,
    contenus: { fr: 'Version publiée initiale.', en: 'Initial published version.' },
    dateModificationUtc: '2026-09-01T08:00:00Z',
    datePublicationUtc: '2026-09-01T08:00:00Z',
  },
  brouillon: null,
};

describe('AdminTermsPageComponent', () => {
  let fixture: ComponentFixture<AdminTermsPageComponent>;
  let api: {
    getTerms: ReturnType<typeof vi.fn>;
    saveTermsDraft: ReturnType<typeof vi.fn>;
    publishTerms: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    api = {
      getTerms: vi.fn(() => of(INITIAL_STATE)),
      saveTermsDraft: vi.fn((contenus) =>
        of({ id: 2, contenus, dateModificationUtc: '2026-12-09T10:00:00Z', datePublicationUtc: null }),
      ),
      publishTerms: vi.fn(() =>
        of({
          id: 2,
          contenus: { fr: 'Nouvelle version.' },
          dateModificationUtc: '2026-12-09T10:00:00Z',
          datePublicationUtc: '2026-12-09T10:05:00Z',
        }),
      ),
    };

    await TestBed.configureTestingModule({
      imports: [AdminTermsPageComponent],
      providers: [provideRouter([]), provideTranslateService(), { provide: AdminContentApiService, useValue: api }],
    }).compileComponents();

    fixture = TestBed.createComponent(AdminTermsPageComponent);
    fixture.detectChanges();
  });

  it('affiche la version publiée, ouvre l’éditeur via Modifier, bloque la publication tant que le brouillon n’est pas enregistré puis publie', () => {
    const cmp = fixture.componentInstance;
    expect(cmp.editing()).toBe(false);
    expect(cmp.publishedPreviewText()).toBe('Version publiée initiale.');
    expect(cmp.canPublish()).toBe(false);

    cmp.startEditing();
    expect(cmp.editing()).toBe(true);

    // Texte français vide refusé.
    cmp.onTextInput({ target: { value: '   ' } } as unknown as Event);
    cmp.saveDraft();
    expect(cmp.errorKey()).toBe('admin.terms.errors.frenchRequired');
    expect(api.saveTermsDraft).not.toHaveBeenCalled();

    // Enregistrement d'un brouillon valide.
    cmp.onTextInput({ target: { value: 'Nouvelle version.' } } as unknown as Event);
    expect(cmp.dirty()).toBe(true);
    expect(cmp.canPublish()).toBe(false);

    cmp.saveDraft();
    expect(api.saveTermsDraft).toHaveBeenCalledTimes(1);
    expect(cmp.dirty()).toBe(false);
    expect(cmp.canPublish()).toBe(true);

    // Une modification non enregistrée désactive à nouveau la publication.
    cmp.onTextInput({ target: { value: 'Nouvelle version modifiée.' } } as unknown as Event);
    expect(cmp.canPublish()).toBe(false);
    cmp.saveDraft();
    expect(cmp.canPublish()).toBe(true);

    // Publication confirmée.
    cmp.confirmPublish();
    expect(api.publishTerms).toHaveBeenCalledTimes(1);
    expect(cmp.state().brouillon).toBeNull();
    expect(cmp.editing()).toBe(false);
    expect(cmp.noticeKey()).toBe('admin.terms.notices.published');
  });
});

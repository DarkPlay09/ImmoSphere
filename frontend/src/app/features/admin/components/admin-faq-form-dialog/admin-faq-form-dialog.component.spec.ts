import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';
import { of } from 'rxjs';

import { AdminContentApiService } from '../../data-access/admin-content-api.service';
import type { AdminFaqQuestion } from '../../models/admin-content.model';
import { AdminFaqFormDialogComponent } from './admin-faq-form-dialog.component';

const EXISTING: AdminFaqQuestion = {
  id: 7,
  categorie: 'recherche',
  textes: {
    fr: { question: 'Comment chercher ?', reponse: 'Via les filtres.' },
    en: { question: 'How to search?', reponse: 'Via the filters.' },
  },
};

describe('AdminFaqFormDialogComponent', () => {
  let fixture: ComponentFixture<AdminFaqFormDialogComponent>;
  let api: { createFaq: ReturnType<typeof vi.fn>; updateFaq: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    api = {
      createFaq: vi.fn(() => of(EXISTING)),
      updateFaq: vi.fn(() => of(EXISTING)),
    };

    await TestBed.configureTestingModule({
      imports: [AdminFaqFormDialogComponent],
      providers: [provideTranslateService(), { provide: AdminContentApiService, useValue: api }],
    }).compileComponents();
  });

  it('refuse une question française vide ou une traduction incomplète puis crée la question', () => {
    fixture = TestBed.createComponent(AdminFaqFormDialogComponent);
    fixture.componentRef.setInput('categories', ['recherche']);
    fixture.detectChanges();

    const cmp = fixture.componentInstance;
    const savedSpy = vi.fn();
    cmp.saved.subscribe(savedSpy);

    cmp.submit();
    expect(cmp.errorKey()).toBe('admin.faq.errors.frenchRequired');
    expect(api.createFaq).not.toHaveBeenCalled();

    cmp.value.update((v) => ({
      categorie: 'recherche',
      textes: {
        ...v.textes,
        fr: { question: 'Nouvelle question ?', reponse: 'Nouvelle réponse.' },
        nl: { question: 'Nieuwe vraag?', reponse: '' },
      },
    }));
    cmp.submit();
    expect(cmp.errorKey()).toBe('admin.faq.errors.translationIncomplete');
    expect(api.createFaq).not.toHaveBeenCalled();

    cmp.value.update((v) => ({
      ...v,
      textes: { ...v.textes, nl: { question: 'Nieuwe vraag?', reponse: 'Nieuw antwoord.' } },
    }));
    cmp.submit();

    expect(api.createFaq).toHaveBeenCalledWith({
      categorie: 'recherche',
      textes: {
        fr: { question: 'Nouvelle question ?', reponse: 'Nouvelle réponse.' },
        nl: { question: 'Nieuwe vraag?', reponse: 'Nieuw antwoord.' },
      },
    });
    expect(savedSpy).toHaveBeenCalledTimes(1);
  });

  it('pré-remplit la question existante et appelle updateFaq', () => {
    fixture = TestBed.createComponent(AdminFaqFormDialogComponent);
    fixture.componentRef.setInput('question', EXISTING);
    fixture.componentRef.setInput('categories', ['recherche']);
    fixture.detectChanges();

    const cmp = fixture.componentInstance;
    cmp.submit();

    expect(api.updateFaq).toHaveBeenCalledWith(7, {
      categorie: 'recherche',
      textes: EXISTING.textes,
    });
  });
});

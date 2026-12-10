import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';
import { of } from 'rxjs';

import { AdminContentApiService } from '../../data-access/admin-content-api.service';
import type { AdminFaqPage } from '../../models/admin-content.model';
import { AdminFaqPageComponent } from './admin-faq-page.component';

const FAQ_PAGE: AdminFaqPage = {
  elements: [
    {
      id: 1,
      categorie: 'recherche',
      textes: {
        fr: { question: 'Comment chercher ?', reponse: 'Utilisez les filtres.' },
        en: { question: 'How to search?', reponse: 'Use the filters.' },
      },
    },
  ],
  total: 1,
  page: 1,
  taillePage: 10,
  totalPages: 1,
  categories: ['recherche', 'compte'],
};

describe('AdminFaqPageComponent', () => {
  let fixture: ComponentFixture<AdminFaqPageComponent>;
  let api: { getFaq: ReturnType<typeof vi.fn>; deleteFaq: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    api = {
      getFaq: vi.fn(() => of(FAQ_PAGE)),
      deleteFaq: vi.fn(() => of(undefined)),
    };

    await TestBed.configureTestingModule({
      imports: [AdminFaqPageComponent],
      providers: [provideTranslateService(), { provide: AdminContentApiService, useValue: api }],
    }).compileComponents();

    fixture = TestBed.createComponent(AdminFaqPageComponent);
    fixture.detectChanges();
  });

  it('filtre par catégorie et demande confirmation avant de retirer une question', () => {
    const cmp = fixture.componentInstance;
    expect(api.getFaq).toHaveBeenCalledTimes(1);

    cmp.onCategoryChange({ target: { value: 'recherche' } } as unknown as Event);
    fixture.detectChanges();
    expect(api.getFaq).toHaveBeenLastCalledWith(expect.objectContaining({ categorie: 'recherche', page: 1 }));

    cmp.askDelete(FAQ_PAGE.elements[0]);
    expect(cmp.toDelete()?.id).toBe(1);
    expect(api.deleteFaq).not.toHaveBeenCalled();

    cmp.confirmDelete();
    expect(api.deleteFaq).toHaveBeenCalledWith(1);
    expect(cmp.noticeKey()).toBe('admin.faq.notices.deleted');
  });
});

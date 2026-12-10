import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';

import { TermsService } from '../../data-access/terms.service';
import { TermsComponent, termsErrorKey, termsParagraphs } from './terms.component';

describe('TermsComponent', () => {
  let fixture: ComponentFixture<TermsComponent>;
  let service: { getPublished: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    service = {
      getPublished: vi.fn(() =>
        of({
          langue: 'fr',
          contenu: '1. Objet\n\n2. Comptes',
          datePublicationUtc: '2026-09-01T08:00:00Z',
        }),
      ),
    };

    await TestBed.configureTestingModule({
      imports: [TermsComponent],
      providers: [provideRouter([]), provideTranslateService(), { provide: TermsService, useValue: service }],
    }).compileComponents();
  });

  it('découpe les paragraphes et affiche la version publiée et sa date', () => {
    fixture = TestBed.createComponent(TermsComponent);
    fixture.detectChanges();

    expect(termsParagraphs('A\n\nB\n\n  ')).toEqual(['A', 'B']);
    expect(fixture.componentInstance.paragraphs()).toEqual(['1. Objet', '2. Comptes']);
    expect(fixture.componentInstance.publicationDate()).toBeTruthy();
  });

  it('affiche le message dédié quand aucune version n’est publiée (404)', () => {
    service.getPublished.mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 404 })));

    fixture = TestBed.createComponent(TermsComponent);
    fixture.detectChanges();

    expect(termsErrorKey(new HttpErrorResponse({ status: 404 }))).toBe('terms.notPublished');
    expect(fixture.componentInstance.errorKey()).toBe('terms.notPublished');
  });
});

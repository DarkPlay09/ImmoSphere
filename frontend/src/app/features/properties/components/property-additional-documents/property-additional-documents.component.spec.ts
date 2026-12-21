import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';

import { PropertyAdditionalDocumentsComponent } from './property-additional-documents.component';

describe('PropertyAdditionalDocumentsComponent', () => {
  let fixture: ComponentFixture<PropertyAdditionalDocumentsComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [PropertyAdditionalDocumentsComponent],
      providers: [provideTranslateService()],
    }).compileComponents();

    fixture = TestBed.createComponent(PropertyAdditionalDocumentsComponent);
    fixture.componentRef.setInput('documents', [
      {
        id: 4,
        nom: 'Plan du bien.pdf',
        chemin: 'https://api.immosphere.test/uploads/documents/plan.pdf',
        typeMime: 'application/pdf',
        tailleOctets: 2 * 1024 * 1024,
        ordre: 0,
      },
    ]);
    fixture.detectChanges();
  });

  it('affiche chaque document sous forme de lien téléchargeable', () => {
    const element = fixture.nativeElement as HTMLElement;
    const link = element.querySelector<HTMLAnchorElement>('.documents__link');

    expect(element.textContent).toContain('Plan du bien.pdf');
    expect(element.textContent).toContain('2 Mo');
    expect(link?.href).toBe('https://api.immosphere.test/uploads/documents/plan.pdf');
    expect(link?.getAttribute('download')).toBe('Plan du bien.pdf');
  });
});

import { TestBed } from '@angular/core/testing';
import { TranslateService, provideTranslateService } from '@ngx-translate/core';

import { AgenceSpecifications } from '../../models/agence.model';
import { AgenceSpecsComponent } from './agence-specs.component';

describe('AgenceSpecsComponent', () => {
  const render = (specifications: AgenceSpecifications): HTMLElement => {
    TestBed.configureTestingModule({
      imports: [AgenceSpecsComponent],
      providers: [provideTranslateService()],
    });
    const translate = TestBed.inject(TranslateService);
    translate.setTranslation('en', {
      agences: {
        detail: {
          specsTitle: 'Agency services',
          specs: {
            zone: 'Area of activity',
            propertyTypes: 'Property types',
            transactionPoles: 'Transaction types offered',
            languages: 'Languages spoken',
          },
          propertyTypeValues: {
            APPARTEMENTS: 'Apartments',
            MAISONS_DE_MAITRE: 'Townhouses',
          },
          serviceValues: {
            VENTE: 'Sales',
            LOCATION: 'Rentals',
          },
          languages: {
            fr: 'French',
            es: 'Spanish',
          },
          nativeLanguage: '{{language}} (native)',
        },
      },
    });
    translate.use('en');

    const fixture = TestBed.createComponent(AgenceSpecsComponent);
    fixture.componentRef.setInput('specifications', specifications);
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  };

  it('traduit les codes stables de biens, transactions et langues dans la langue active', () => {
    const element = render({
      zone: 'Liège, Seraing',
      propertyTypes: 'APPARTEMENTS, MAISONS_DE_MAITRE',
      transactionPoles: 'VENTE, LOCATION',
      languages: [{ code: 'fr', native: true }, { code: 'es' }],
    });

    expect(element.querySelector('.agence-specs__title')?.textContent?.trim()).toBe('Agency services');
    expect(element.textContent).toContain('Apartments, Townhouses');
    expect(element.textContent).toContain('Sales, Rentals');
    expect(element.textContent).toContain('French (native)');
    expect(element.textContent).toContain('Spanish');
    expect(element.textContent).not.toContain('APPARTEMENTS');
    expect(element.textContent).not.toContain('agences.detail');
  });

  it('masque les lignes vides et conserve le texte libre tel quel', () => {
    const element = render({
      zone: '   ',
      propertyTypes: 'Villas de caractère',
      transactionPoles: '',
      languages: [],
    });

    expect(element.querySelectorAll('.agence-specs__item')).toHaveLength(1);
    expect(element.querySelector('.agence-specs__value')?.textContent?.trim()).toBe('Villas de caractère');
  });
});

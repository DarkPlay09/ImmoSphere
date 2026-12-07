import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideTranslateService, TranslateService } from '@ngx-translate/core';

import type { CouvertureInternetBienResponseDto } from '../../data-access/property-detail-response.model';
import { PropertyConnectivityComponent } from './property-connectivity.component';

describe('PropertyConnectivityComponent', () => {
  let fixture: ComponentFixture<PropertyConnectivityComponent>;
  let element: HTMLElement;

  const fiber: CouvertureInternetBienResponseDto = {
    operateur: 'Proximus',
    typeReseau: 'FTTH/B',
    technologie: 'XGSPON',
    descendantMinMbps: 500,
    descendantMaxMbps: 900,
    montantMinMbps: 100,
    montantMaxMbps: null,
    verifieLeUtc: '2026-12-07T10:00:00Z',
  };
  const cable: CouvertureInternetBienResponseDto = {
    ...fiber,
    operateur: 'VOO / Orange',
    typeReseau: 'HFC',
    technologie: 'DOCSIS',
    descendantMinMbps: 200,
    descendantMaxMbps: 1200,
    montantMinMbps: null,
    montantMaxMbps: null,
  };
  const unknown: CouvertureInternetBienResponseDto = {
    ...fiber,
    operateur: 'Telenet / Wyre',
    descendantMinMbps: null,
    descendantMaxMbps: null,
    montantMinMbps: null,
    montantMaxMbps: null,
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [PropertyConnectivityComponent],
      providers: [provideTranslateService()],
    });
    const translate = TestBed.inject(TranslateService);
    translate.setTranslation('fr', {
      propertyDetail: {
        connectivity: {
          empty: 'Débit estimé non disponible pour ce bien.',
          range: '{{min}} à {{max}} Mbit/s',
          atLeast: 'À partir de {{value}} Mbit/s',
          unknown: 'Non disponible',
          fiber: 'Fibre',
        },
      },
    });
    translate.use('fr');
    fixture = TestBed.createComponent(PropertyConnectivityComponent);
    element = fixture.nativeElement;
  });

  it('présélectionne la meilleure borne basse et actualise la carte via le sélecteur partagé', () => {
    fixture.componentRef.setInput('coverage', [cable, unknown, fiber]);
    fixture.detectChanges();

    const trigger = element.querySelector<HTMLButtonElement>('app-select button')!;
    expect(trigger.textContent).toContain('Proximus');
    expect(element.textContent).toContain('500 à 900 Mbit/s');
    expect(element.textContent).toContain('À partir de 100 Mbit/s');
    expect(element.textContent).toContain('Fibre');

    trigger.click();
    fixture.detectChanges();
    const options = Array.from(element.querySelectorAll<HTMLButtonElement>('app-select li button'));
    expect(options.map((option) => option.textContent?.trim())).toEqual([
      'Proximus',
      'VOO / Orange',
    ]);
    options[1].click();
    fixture.detectChanges();

    expect(trigger.textContent).toContain('VOO / Orange');
    expect(element.textContent).toContain('Non disponible');
    expect(element.textContent).toContain('HFC');
    expect(element.textContent).not.toContain('500 à 900 Mbit/s');
  });

  it('conserve le conteneur et affiche le message en l’absence de débit utilisable', () => {
    fixture.detectChanges();
    expect(element.querySelector('.connectivity__empty')?.textContent).toContain(
      'Débit estimé non disponible',
    );

    fixture.componentRef.setInput('coverage', [unknown]);
    fixture.detectChanges();
    expect(element.querySelector('app-select')).toBeNull();
    expect(element.querySelector('.connectivity__empty')?.textContent).toContain(
      'Débit estimé non disponible',
    );
  });
});

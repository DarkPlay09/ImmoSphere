import { TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';

import { environment } from '../../../../../../environments/environments';
import { MOCK_AGENCES } from '../../data/agences.mock';
import { Agence } from '../../models/agence.model';
import { AgenceHeaderComponent } from './agence-header.component';

describe('AgenceHeaderComponent', () => {
  const render = (agence: Agence): HTMLElement => {
    TestBed.configureTestingModule({
      imports: [AgenceHeaderComponent],
      providers: [provideTranslateService()],
    });
    const fixture = TestBed.createComponent(AgenceHeaderComponent);
    fixture.componentRef.setInput('agence', agence);
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  };

  const withoutBadges: Agence = {
    ...MOCK_AGENCES[0],
    ipiNumber: undefined,
    federiaMember: undefined,
    bce: undefined,
    foundedYear: undefined,
  };

  it('affiche « Fondée en … » quand l’agence a renseigné son année de fondation', () => {
    const element = render({ ...withoutBadges, foundedYear: 2005 });

    const badge = element.querySelector('.agence-header__badge--founded');
    expect(badge?.textContent).toContain('agences.detail.foundedIn');
    expect(element.querySelector('.agence-header__badges')).not.toBeNull();
  });

  it('n’affiche ni badge de fondation ni liste de badges vide sans année ni agrément', () => {
    const element = render(withoutBadges);

    expect(element.querySelector('.agence-header__badge--founded')).toBeNull();
    expect(element.querySelector('.agence-header__badges')).toBeNull();
  });

  it('n’affiche pas la description de l’agence dans l’en-tête (évite le doublon avec « À propos »)', () => {
    const element = render(MOCK_AGENCES[0]);

    expect(element.querySelector('.agence-header__description')).toBeNull();
    expect(element.textContent).not.toContain(MOCK_AGENCES[0].description);
  });

  it('résout le chemin relatif du logo téléversé vers l’origine de l’API et affiche le placeholder sans logo', () => {
    const withLogo = render({ ...MOCK_AGENCES[0], logoUrl: '/uploads/agences/1/nouveau-logo.png' });
    const img = withLogo.querySelector<HTMLImageElement>('img.agence-header__logo');
    expect(img).not.toBeNull();
    expect(img?.getAttribute('src')).toBe(`${environment.apiUrl}/uploads/agences/1/nouveau-logo.png`);
  });

  it('conserve intacte une URL de logo absolue', () => {
    const withAbsolute = render({ ...MOCK_AGENCES[0], logoUrl: 'https://cdn.example.test/logo.webp' });
    expect(withAbsolute.querySelector<HTMLImageElement>('img.agence-header__logo')?.getAttribute('src')).toBe(
      'https://cdn.example.test/logo.webp',
    );
  });
});

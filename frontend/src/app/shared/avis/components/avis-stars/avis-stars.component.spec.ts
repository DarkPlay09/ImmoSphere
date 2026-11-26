import { ComponentFixture, TestBed } from '@angular/core/testing';
import { TranslateService, provideTranslateService } from '@ngx-translate/core';

import { AvisStarsComponent } from './avis-stars.component';

describe('AvisStarsComponent', () => {
  let fixture: ComponentFixture<AvisStarsComponent>;
  let translate: TranslateService;

  const host = (): HTMLElement => fixture.nativeElement.querySelector('.avis-stars') as HTMLElement;
  const stars = (): HTMLElement[] => Array.from(fixture.nativeElement.querySelectorAll('.avis-stars__star'));

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AvisStarsComponent],
      providers: [provideTranslateService()],
    }).compileComponents();

    translate = TestBed.inject(TranslateService);
    translate.setTranslation('fr', { avis: { stars: { label: 'Note de {{rating}} sur 5' } } });
    translate.setTranslation('en', { avis: { stars: { label: 'Rated {{rating}} out of 5' } } });
    translate.use('fr');

    fixture = TestBed.createComponent(AvisStarsComponent);
    fixture.componentRef.setInput('rating', 4.3);
    fixture.detectChanges();
  });

  it('affiche cinq étoiles : quatre pleines et une demie pour 4,3', () => {
    expect(stars().map((star) => star.textContent?.trim())).toEqual(['star', 'star', 'star', 'star', 'star_half']);
    expect(stars().filter((star) => star.classList.contains('avis-stars__star--filled'))).toHaveLength(5);
  });

  it('laisse les étoiles vides non remplies', () => {
    fixture.componentRef.setInput('rating', 2);
    fixture.detectChanges();

    expect(stars().map((star) => star.classList.contains('avis-stars__star--filled'))).toEqual([
      true, true, false, false, false,
    ]);
  });

  it('expose un nom accessible traduit, avec la note au format de la langue', () => {
    expect(host().getAttribute('role')).toBe('img');
    expect(host().getAttribute('aria-label')).toBe('Note de 4,3 sur 5');

    translate.use('en');
    fixture.detectChanges();

    expect(host().getAttribute('aria-label')).toBe('Rated 4.3 out of 5');
  });

  it('masque les formes décoratives aux lecteurs d’écran', () => {
    expect(stars().map((star) => star.getAttribute('aria-hidden'))).toEqual(['true', 'true', 'true', 'true', 'true']);
  });

  it('applique la taille demandée, petite par défaut', () => {
    expect(host().classList).toContain('avis-stars--small');

    fixture.componentRef.setInput('size', 'large');
    fixture.detectChanges();

    expect(host().classList).toContain('avis-stars--large');
  });
});

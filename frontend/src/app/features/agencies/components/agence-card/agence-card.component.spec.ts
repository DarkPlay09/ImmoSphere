import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { TranslateService, provideTranslateService } from '@ngx-translate/core';

import { environment } from '../../../../../../environments/environments';
import { MOCK_AGENCES } from '../../data/agences.mock';
import { Agence } from '../../models/agence.model';
import { AgenceCardComponent } from './agence-card.component';

describe('AgenceCardComponent', () => {
  let fixture: ComponentFixture<AgenceCardComponent>;

  const render = async (agence: Agence): Promise<HTMLElement> => {
    fixture.componentRef.setInput('agence', agence);
    fixture.detectChanges();
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AgenceCardComponent],
      providers: [provideRouter([]), provideTranslateService()],
    }).compileComponents();

    TestBed.inject(TranslateService).setTranslation('fr', {
      agences: { card: { rating: '{{rating}} / 5' } },
      avis: {
        badge: {
          reviews: '{{count}} avis clients vérifiés',
          reviewsOne: '1 avis client vérifié',
          noRating: 'Aucune note pour l’instant',
        },
      },
    });
    TestBed.inject(TranslateService).use('fr');

    fixture = TestBed.createComponent(AgenceCardComponent);
  });

  it('affiche le nom, la localité et le lien vers le profil', async () => {
    const element = await render(MOCK_AGENCES[0]!);

    expect(element.querySelector('.agence-card__name')?.textContent).toContain('Horizon Immo Liège');
    expect(element.querySelector('.agence-card__location')?.textContent).toContain('Liège · Quai de la Meuse & Centre');
    expect(element.querySelector('.agence-card__button--primary')?.getAttribute('href')).toBe('/agences/1');
  });

  it('affiche un placeholder quand le logo est absent', async () => {
    const element = await render({ ...MOCK_AGENCES[0]!, logoUrl: undefined });

    expect(element.querySelector('.agence-card__logo--placeholder')?.textContent?.trim()).toBe('H');
    expect(element.querySelector('img.agence-card__logo')).toBeNull();
  });

  it('affiche le logo résolu vers l’API quand un chemin relatif est fourni', async () => {
    const element = await render({ ...MOCK_AGENCES[0]!, logoUrl: '/uploads/agences/1/logo.png' });

    expect(element.querySelector('img.agence-card__logo')?.getAttribute('src')).toBe(
      `${environment.apiUrl}/uploads/agences/1/logo.png`,
    );
  });

  it('affiche la note sur 5 et le nombre d’avis calculés à partir des avis, au pluriel', async () => {
    const element = await render({ ...MOCK_AGENCES[0]!, rating: 4.7, reviewCount: 3 });

    expect(element.querySelector('.agence-card__rating')?.textContent?.trim()).toBe('star 4,7 / 5');
    expect(element.querySelector('.agence-card__review-count')?.textContent?.trim()).toBe('3 avis clients vérifiés');
    expect(element.querySelector('.agence-card__no-rating')).toBeNull();
  });

  it('accorde le nombre d’avis au singulier pour un seul avis', async () => {
    const element = await render({ ...MOCK_AGENCES[0]!, rating: 4, reviewCount: 1 });

    expect(element.querySelector('.agence-card__review-count')?.textContent?.trim()).toBe('1 avis client vérifié');
  });

  it('affiche « aucune note » à la place de la note pour une agence sans avis, sans les biens absents', async () => {
    const element = await render({
      ...MOCK_AGENCES[0]!,
      rating: undefined,
      reviewCount: undefined,
      propertyCount: undefined,
    });

    expect(element.querySelector('.agence-card__reviews .agence-card__no-rating')?.textContent?.trim()).toBe(
      'Aucune note pour l’instant',
    );
    expect(element.querySelector('.agence-card__rating')).toBeNull();
    expect(element.querySelector('.agence-card__dot')).toBeNull();
    expect(element.querySelector('.agence-card__available')).toBeNull();
    expect(element.querySelector('.agence-card__button--muted')).toBeNull();
  });

  it('masque la ligne et le bouton « biens en vente » quand l’API renvoie 0 bien sans avis', async () => {
    const element = await render({ ...MOCK_AGENCES[0]!, rating: undefined, reviewCount: undefined, propertyCount: 0 });

    expect(element.querySelector('.agence-card__no-rating')).not.toBeNull();
    expect(element.querySelector('.agence-card__available')).toBeNull();
    expect(element.querySelector('.agence-card__button--muted')).toBeNull();
  });

  it('affiche « aucune note » et les biens disponibles quand il n’y a pas d’avis', async () => {
    const element = await render({ ...MOCK_AGENCES[0]!, rating: undefined, reviewCount: undefined, propertyCount: 3 });

    expect(element.querySelector('.agence-card__no-rating')).not.toBeNull();
    expect(element.querySelector('.agence-card__available')).not.toBeNull();
    expect(element.querySelector('.agence-card__button--muted')).not.toBeNull();
  });

  it('traite une note sans aucun avis comme « aucune note »', async () => {
    const element = await render({ ...MOCK_AGENCES[0]!, rating: 4.7, reviewCount: 0 });

    expect(element.querySelector('.agence-card__no-rating')).not.toBeNull();
    expect(element.querySelector('.agence-card__rating')).toBeNull();
  });

  it('masque le bouton Contacter sans adresse e-mail', async () => {
    const element = await render({ ...MOCK_AGENCES[0]!, email: undefined });

    expect(element.querySelector('.agence-card__button--ghost')).toBeNull();
  });

  it('propose un lien mailto: vers l’agence, avec un libellé accessible traduit', async () => {
    const element = await render(MOCK_AGENCES[0]!);
    const contact = element.querySelector<HTMLAnchorElement>('.agence-card__button--ghost')!;

    expect(contact.tagName).toBe('A');
    expect(contact.getAttribute('href')).toBe('mailto:contact@horizon-immo-liege.be');
    expect(contact.getAttribute('aria-label')).toBe('agences.contact.label');
  });

  it('encode l’adresse dans le lien mailto:', async () => {
    const element = await render({ ...MOCK_AGENCES[0]!, email: 'jean+agence@exemple.be' });

    expect(element.querySelector('.agence-card__button--ghost')?.getAttribute('href')).toBe(
      'mailto:jean%2Bagence@exemple.be',
    );
  });

  it('le lien Contacter ne mène pas au profil ; seul « Voir l’agence » y mène', async () => {
    const element = await render(MOCK_AGENCES[0]!);
    const contact = element.querySelector('.agence-card__button--ghost')!;

    expect(contact.getAttribute('href')).not.toContain('/agences');
    expect(contact.closest('a[href^="/agences"]')).toBeNull();
    expect(element.querySelector('.agence-card__button--primary')?.getAttribute('href')).toBe('/agences/1');
  });

  it('s’affiche normalement sans région', async () => {
    const element = await render({ ...MOCK_AGENCES[0]!, region: undefined });

    expect(element.querySelector('.agence-card__name')?.textContent).toContain('Horizon Immo Liège');
    expect(element.querySelector('.agence-card__location')?.textContent).toContain('Liège');
    expect(element.textContent).not.toContain('undefined');
  });
});

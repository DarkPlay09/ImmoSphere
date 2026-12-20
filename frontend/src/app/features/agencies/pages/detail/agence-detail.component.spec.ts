import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { NEVER, Observable, of, throwError } from 'rxjs';

import { buildAvisPage } from '../../../../shared/avis/data/avis-mock-page';
import { MOCK_AVIS_SEVERAL_PAGES } from '../../../../shared/avis/data/avis.mock';
import { Avis, AvisPage } from '../../../../shared/avis/models/avis.model';
import { AVIS_PAGE_SIZE, AvisService } from '../../../../shared/avis/services/avis.service';
import { AgencesService } from '../../data-access/agences.service';
import { MOCK_AGENCES } from '../../data/agences.mock';
import { Agence } from '../../models/agence.model';
import { AgenceDetailComponent } from './agence-detail.component';

describe('AgenceDetailComponent', () => {
  // Service synchrone pour les tests, sans délai simulé.
  const agencesServiceStub = {
    getById: (id: number) => of(MOCK_AGENCES.find((agence) => agence.id === id) ?? null),
  };

  const render = async (id: string): Promise<HTMLElement> => {
    await TestBed.configureTestingModule({
      imports: [AgenceDetailComponent],
      providers: [
        provideRouter([]),
        provideTranslateService(),
        { provide: AgencesService, useValue: agencesServiceStub },
        { provide: ActivatedRoute, useValue: { paramMap: of(convertToParamMap({ id })) } },
      ],
    }).compileComponents();

    const fixture: ComponentFixture<AgenceDetailComponent> = TestBed.createComponent(AgenceDetailComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  };

  it('affiche le profil d’une agence existante', async () => {
    const element = await render('1');

    expect(element.querySelector('.agence-header__name')?.textContent).toContain('Horizon Immo Liège');
    expect(element.querySelector('.agence-detail__breadcrumb-current')?.textContent).toContain('Horizon Immo Liège');
    expect(element.querySelectorAll('.agence-header__badge')).toHaveLength(3);
    expect(element.querySelectorAll('.agence-about__highlight')).toHaveLength(3);
    expect(element.querySelectorAll('.agence-specs__language')).toHaveLength(3);
    expect(element.textContent).toContain('Quai de la Meuse 48, 4000 Liège');
    expect(element.querySelector('.agence-contact__link--phone')?.getAttribute('href')).toBe('tel:+3242205870');
  });

  it('masque les informations absentes', async () => {
    // Agence 7 : ni site, ni horaires, ni Federia, ni « À propos ».
    const element = await render('7');

    expect(element.querySelector('.agence-header__badge--federia')).toBeNull();
    expect(element.querySelector('.agence-about__highlights')).toBeNull();
    expect(element.querySelector('a[target="_blank"]')).toBeNull();
    // La description courte remplace le texte « À propos ».
    expect(element.querySelector('.agence-about__text')?.textContent).toContain('Agence familiale du Brabant wallon');
  });

  it('affiche un message clair pour une agence inconnue', async () => {
    const element = await render('999');

    expect(element.querySelector('.agence-detail__not-found')).not.toBeNull();
    expect(element.querySelector('.agence-detail__not-found a')?.getAttribute('href')).toBe('/agences');
  });

  it('traite un identifiant non numérique comme introuvable', async () => {
    const element = await render('abc');

    expect(element.querySelector('.agence-detail__not-found')).not.toBeNull();
  });
});

describe('AgenceDetailComponent en cas d’erreur', () => {
  it('affiche un message d’erreur si le chargement échoue', async () => {
    await TestBed.configureTestingModule({
      imports: [AgenceDetailComponent],
      providers: [
        provideRouter([]),
        provideTranslateService(),
        { provide: AgencesService, useValue: { getById: () => throwError(() => new Error('réseau')) } },
        { provide: ActivatedRoute, useValue: { paramMap: of(convertToParamMap({ id: '1' })) } },
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(AgenceDetailComponent);
    fixture.detectChanges();
    await fixture.whenStable();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('.agence-detail__status[role="alert"]')?.textContent).toContain('agences.loadError');
    expect(element.querySelector('.agence-detail__not-found')).toBeNull();
  });
});

describe('AgenceDetailComponent — éléments optionnels', () => {
  /** Jeu de données complet : tous les champs optionnels renseignés. */
  const complete: Agence = MOCK_AGENCES[0]!;

  /** Même agence sans aucun champ optionnel, avec un seul paragraphe de présentation. */
  const minimal: Agence = {
    ...complete,
    district: undefined,
    ipiNumber: undefined,
    federiaMember: undefined,
    openingHours: undefined,
    about: [complete.about![0]!],
    highlights: undefined,
    rating: undefined,
    reviewCount: undefined,
    propertyCount: undefined,
  };

  const render = async (agence: Agence): Promise<{ element: HTMLElement; detectChanges: () => void }> => {
    await TestBed.configureTestingModule({
      imports: [AgenceDetailComponent],
      providers: [
        provideRouter([]),
        provideTranslateService(),
        { provide: AgencesService, useValue: { getById: () => of(agence) } },
        { provide: ActivatedRoute, useValue: { paramMap: of(convertToParamMap({ id: String(agence.id) })) } },
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(AgenceDetailComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    return { element: fixture.nativeElement as HTMLElement, detectChanges: () => fixture.detectChanges() };
  };

  describe('jeu de données complet', () => {
    let element: HTMLElement;

    beforeEach(async () => {
      ({ element } = await render(complete));
    });

    it('affiche les badges IPI et Federia', () => {
      expect(element.querySelector('.agence-header__badge--ipi')?.textContent).toContain('agences.detail.ipiNumber');
      expect(element.querySelector('.agence-header__badge--federia')).not.toBeNull();
    });

    it('affiche le quartier dans la localisation', () => {
      expect(element.querySelector('.agence-header__location')?.textContent).toContain('Quai de la Meuse & Centre');
    });

    it('affiche les horaires d’ouverture', () => {
      expect(element.textContent).toContain('agences.detail.hours');
      expect(element.textContent).toContain('agences.detail.hoursLine');
    });

    it('affiche les trois points forts et les deux paragraphes de présentation', () => {
      expect(element.querySelectorAll('.agence-about__highlight')).toHaveLength(3);
      expect(element.querySelectorAll('.agence-about__text p')).toHaveLength(2);
      expect(element.querySelectorAll('.agence-about__text p')[1]?.textContent).toContain('vérification approfondie');
    });
  });

  describe('jeu de données minimal', () => {
    let element: HTMLElement;

    beforeEach(async () => {
      ({ element } = await render(minimal));
    });

    it('masque les badges IPI et Federia', () => {
      expect(element.querySelector('.agence-header__badge--ipi')).toBeNull();
      expect(element.querySelector('.agence-header__badge--federia')).toBeNull();
    });

    it('masque le quartier, les horaires et les points forts', () => {
      expect(element.querySelector('.agence-header__location')?.textContent).not.toContain('·');
      expect(element.textContent).not.toContain('agences.detail.hours');
      expect(element.querySelector('.agence-about__highlights')).toBeNull();
    });

    it('n’affiche qu’un paragraphe de présentation', () => {
      expect(element.querySelectorAll('.agence-about__text p')).toHaveLength(1);
    });
  });

  it('affiche le profil sans région, sans texte vide', async () => {
    const { element } = await render({ ...complete, region: undefined });

    expect(element.querySelector('.agence-header__name')?.textContent).toContain('Horizon Immo Liège');
    expect(element.querySelector('.agence-header__location')?.textContent).toContain('Liège');
    expect(element.textContent).not.toContain('undefined');
  });

  it('n’affiche la description qu’une seule fois lorsque le champ about est absent', async () => {
    const description = 'Description unique de l’agence.';
    const { element } = await render({ ...minimal, about: undefined, description });

    const occurrences = (element.textContent ?? '').split(description).length - 1;
    expect(occurrences).toBe(1);
    expect(element.querySelector('app-agence-header')?.textContent).not.toContain(description);
    expect(element.querySelector('.agence-about__text')?.textContent).toContain(description);
  });

  it('n’affiche aucun bloc « À propos » lorsque la description est vide', async () => {
    const { element } = await render({ ...minimal, about: undefined, description: '   ', highlights: undefined });

    expect(element.querySelector('app-agence-about')).toBeNull();
    expect(element.querySelector('.agence-detail__columns--single')).not.toBeNull();
  });

  it('bascule le favori localement au clic', async () => {
    const { element, detectChanges } = await render(complete);
    const favorite = element.querySelector<HTMLButtonElement>('.agence-header__favorite')!;

    expect(favorite.getAttribute('aria-pressed')).toBe('false');
    expect(favorite.getAttribute('aria-label')).toBe('agences.detail.favoriteAdd');

    favorite.click();
    detectChanges();

    expect(favorite.getAttribute('aria-pressed')).toBe('true');
    expect(favorite.classList).toContain('agence-header__favorite--active');
    expect(favorite.getAttribute('aria-label')).toBe('agences.detail.favoriteRemove');
  });
});

describe('AgenceDetailComponent — contact par e-mail', () => {
  const render = async (agence: Agence): Promise<HTMLElement> => {
    await TestBed.configureTestingModule({
      imports: [AgenceDetailComponent],
      providers: [
        provideRouter([]),
        provideTranslateService(),
        { provide: AgencesService, useValue: { getById: () => of(agence) } },
        { provide: ActivatedRoute, useValue: { paramMap: of(convertToParamMap({ id: String(agence.id) })) } },
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(AgenceDetailComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  };

  it('le bouton « Contacter l’agence » est un lien mailto: avec un libellé accessible', async () => {
    const element = await render(MOCK_AGENCES[0]!);
    const contact = element.querySelector<HTMLAnchorElement>('.agence-header__button')!;

    expect(contact.tagName).toBe('A');
    expect(contact.getAttribute('href')).toBe('mailto:contact@horizon-immo-liege.be');
    expect(contact.getAttribute('aria-label')).toBe('agences.contact.label');
  });

  it('masque le bouton « Contacter l’agence » sans adresse e-mail', async () => {
    const element = await render({ ...MOCK_AGENCES[0]!, email: undefined });

    expect(element.querySelector('.agence-header__button')).toBeNull();
    expect(element.querySelector('a[href^="mailto:"]')).toBeNull();
  });
});

describe('AgenceDetailComponent — avis de l’agence (UC9)', () => {
  let requestedAgenceIds: number[];

  const render = async (
    agence: Agence,
    getByAgence: (agenceId: number, page?: number) => Observable<AvisPage>,
  ): Promise<HTMLElement> => {
    requestedAgenceIds = [];
    await TestBed.configureTestingModule({
      imports: [AgenceDetailComponent],
      providers: [
        provideRouter([]),
        provideTranslateService(),
        { provide: AgencesService, useValue: { getById: () => of(agence) } },
        {
          provide: AvisService,
          useValue: {
            getByAgence: (agenceId: number, page?: number) => {
              requestedAgenceIds.push(agenceId);
              return getByAgence(agenceId, page);
            },
          },
        },
        { provide: ActivatedRoute, useValue: { paramMap: of(convertToParamMap({ id: String(agence.id) })) } },
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(AgenceDetailComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  };

  const singleReview: Avis = {
    id: 1,
    authorName: 'Julie P.',
    rating: 4,
    comment: 'Accueil chaleureux.',
    publishedAt: '2026-10-05T09:00:00Z',
  };

  /** Avis simulés par agence de `agences.mock.ts` : 12 avis (4,3) pour la première, un seul pour la deuxième, aucun sinon. */
  const reviewsByAgence: Record<number, readonly Avis[]> = {
    [MOCK_AGENCES[0]!.id]: MOCK_AVIS_SEVERAL_PAGES,
    [MOCK_AGENCES[1]!.id]: [singleReview],
  };

  const fromMock = (agenceId: number, page = 1): Observable<AvisPage> =>
    of(buildAvisPage(reviewsByAgence[agenceId] ?? [], page, AVIS_PAGE_SIZE));

  it('affiche dans l’en-tête la note moyenne calculée à partir des avis et leur nombre', async () => {
    const element = await render(MOCK_AGENCES[0]!, fromMock);
    const badge = element.querySelector('.agence-header__side app-avis-rating-badge')!;

    expect(badge.querySelector('.avis-rating-badge__average')?.textContent?.trim()).toBe('4,3');
    expect(badge.querySelectorAll('.avis-stars__star')).toHaveLength(5);
    expect(badge.querySelector('.avis-rating-badge__count')?.textContent?.trim()).toBe('avis.badge.reviews');
  });

  it('place la note au-dessus du bouton Contacter l’agence', async () => {
    const element = await render(MOCK_AGENCES[0]!, fromMock);
    const side = element.querySelector('.agence-header__side')!;
    const rating = side.querySelector('app-avis-rating-badge')!;
    const contact = side.querySelector('.agence-header__button')!;

    expect(rating.compareDocumentPosition(contact) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
  });

  it('affiche la section « Avis » avec les avis de l’agence consultée', async () => {
    const element = await render(MOCK_AGENCES[1]!, fromMock);
    const section = element.querySelector('app-agence-avis')!;

    expect(requestedAgenceIds).toEqual([MOCK_AGENCES[1]!.id]);
    expect([...section.querySelectorAll('.avis-card__author')].map((author) => author.textContent?.trim())).toEqual([
      'Julie P.',
    ]);
  });

  it('place la section « Avis » après la présentation de l’agence', async () => {
    const element = await render(MOCK_AGENCES[0]!, fromMock);
    const columns = element.querySelector('.agence-detail__columns')!;
    const avis = element.querySelector('app-agence-avis')!;

    expect(columns.compareDocumentPosition(avis) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
  });

  it('ne charge les avis qu’une fois pour l’en-tête et la section', async () => {
    await render(MOCK_AGENCES[0]!, fromMock);

    expect(requestedAgenceIds).toEqual([MOCK_AGENCES[0]!.id]);
  });

  it('indique l’absence de note dans l’en-tête et un message dans la section pour une agence sans avis', async () => {
    const element = await render(MOCK_AGENCES[6]!, fromMock);

    expect(element.querySelector('.avis-rating-badge__no-rating')?.textContent?.trim()).toBe('avis.badge.noRating');
    expect(element.querySelector('.avis-summary__no-rating')).not.toBeNull();
    expect(element.querySelector('.avis-list__empty')).not.toBeNull();
  });

  it('garde le profil visible et masque la note d’en-tête si les avis ne se chargent pas', async () => {
    const element = await render(MOCK_AGENCES[0]!, () => throwError(() => new Error('réseau')));

    expect(element.querySelector('.agence-header__name')?.textContent).toContain('Horizon Immo Liège');
    expect(element.querySelector('app-avis-rating-badge')).toBeNull();
    expect(element.querySelector('.agence-avis__error')).not.toBeNull();
  });

  it('ne charge aucun avis pour une agence introuvable', async () => {
    requestedAgenceIds = [];
    await TestBed.configureTestingModule({
      imports: [AgenceDetailComponent],
      providers: [
        provideRouter([]),
        provideTranslateService(),
        { provide: AgencesService, useValue: { getById: () => of(null) } },
        { provide: AvisService, useValue: { getByAgence: (agenceId: number) => (requestedAgenceIds.push(agenceId), NEVER) } },
        { provide: ActivatedRoute, useValue: { paramMap: of(convertToParamMap({ id: '999' })) } },
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(AgenceDetailComponent);
    fixture.detectChanges();
    await fixture.whenStable();

    expect(requestedAgenceIds).toEqual([]);
    expect((fixture.nativeElement as HTMLElement).querySelector('app-agence-avis')).toBeNull();
  });

  it('masque la section des biens vendus lorsqu’il n’y en a aucun', async () => {
    const element = await render({ ...MOCK_AGENCES[0]!, recentSoldProperties: [] }, fromMock);

    expect(element.querySelector('app-agence-sold-properties')).toBeNull();
  });

  it('affiche la section « Biens vendus récemment » lorsque l’agence a des biens vendus', async () => {
    const element = await render(
      {
        ...MOCK_AGENCES[0]!,
        recentSoldProperties: [
          {
            id: 50,
            title: 'Maison de maître à Cointe',
            imageUrl: '/images/properties/demo/maison.png',
            propertyType: 'Maison',
            city: 'Liège',
          },
        ],
      },
      fromMock,
    );

    const section = element.querySelector('app-agence-sold-properties');
    expect(section).not.toBeNull();
    expect(section?.textContent).toContain('Maison de maître à Cointe');
    expect(section?.textContent).toContain('Liège');
  });

  it('masque la section des biens en vente lorsqu’il n’y en a aucun', async () => {
    const element = await render({ ...MOCK_AGENCES[0]!, availableProperties: [] }, fromMock);

    expect(element.querySelector('app-agence-available-properties')).toBeNull();
  });

  it('affiche la section « Biens en vente » sous les biens vendus avec un lien vers chaque fiche', async () => {
    const element = await render(
      {
        ...MOCK_AGENCES[0]!,
        recentSoldProperties: [
          { id: 50, title: 'Bien vendu', propertyType: 'Maison', city: 'Liège' },
        ],
        availableProperties: [
          {
            id: 77,
            title: 'Appartement vue Meuse',
            price: 265000,
            propertyType: 'Appartement',
            transactionType: 'sale',
            city: 'Liège',
            postalCode: '4000',
          },
        ],
      },
      fromMock,
    );

    const sold = element.querySelector('app-agence-sold-properties')!;
    const available = element.querySelector('app-agence-available-properties')!;
    expect(available).not.toBeNull();
    expect(sold.compareDocumentPosition(available) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    expect(available.querySelector('a')?.getAttribute('href')).toBe('/properties/77');
  });

  it('masque la section équipe lorsque l’équipe est vide', async () => {
    const element = await render({ ...MOCK_AGENCES[0]!, team: [] }, fromMock);

    expect(element.querySelector('app-agence-team')).toBeNull();
  });

  it('affiche la section équipe avec les membres actifs de l’agence sans e-mail', async () => {
    const element = await render(
      {
        ...MOCK_AGENCES[0]!,
        team: [
          { id: 1, firstName: 'Noah', lastName: 'Lambert', phone: '+32 4 111 22 33' },
          { id: 2, firstName: 'Claire', lastName: 'Renard' },
        ],
      },
      fromMock,
    );

    const team = element.querySelector('app-agence-team')!;
    expect(team).not.toBeNull();
    expect(team.textContent).toContain('Noah Lambert');
    expect(team.textContent).toContain('Claire Renard');
    expect(team.querySelector('a[href^="mailto:"]')).toBeNull();
  });
});

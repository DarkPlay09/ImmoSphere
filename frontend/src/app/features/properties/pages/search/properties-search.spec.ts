import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { of } from 'rxjs';

import { PropertySearchOptionsService } from '../../../../shared/properties/data-access/property-search-options.service';
import { PropertySearchService } from '../../../../shared/properties/data-access/property-search.service';
import { PropertiesSearchComponent } from './properties-search';

import { PropertyDetailApiService } from '../../data-access/property-detail-api.service';

import { EMPTY } from 'rxjs';
import { provideTranslateService, TranslateService } from '@ngx-translate/core';

describe('PropertiesSearchComponent', () => {
  let component: PropertiesSearchComponent;
  let fixture: ComponentFixture<PropertiesSearchComponent>;

  it('transmet à la fiche les critères du résultat sélectionné', () => {
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    component.appliedSearchQuery.set({ nbChambresMin: 3, garage: true });

    component.onDetailsRequested(8);

    expect(navigate).toHaveBeenCalledWith(['/properties', 8], {
      state: { propertySearchContext: { propertyId: 8, query: { nbChambresMin: 3, garage: true }, peb: null } },
    });
  });

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [PropertiesSearchComponent],
      providers: [
        provideTranslateService(),
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        {
          provide: PropertySearchOptionsService,
          useValue: {
            getOptions: () =>
              of({
                typesBiens: [],
                typesTransactions: [],
                pebs: [],
                provinces: [{ id: 1, libelle: 'Liège' }],
                etats: [{ id: 2, libelle: 'Bon état' }],
              }),
          },
        },
        {
          provide: PropertySearchService,
          useValue: {
            search: () => of({ biens: [], total: 0, page: 1, taillePage: 12, nombrePages: 0 }),
            findMunicipalityCenter: ({ localite }: { localite?: string }) =>
              of(localite === 'Liège' ? { latitude: 50.63178, longitude: 5.59047 } : null),
          },
        },
        {
          provide: PropertyDetailApiService,

          useValue: {
            getById: () => EMPTY,
          },
        },
        {
          provide: PropertyDetailApiService,

          useValue: {
            getById: () => EMPTY,
          },
        },
      ],
    }).compileComponents();

    const translate = TestBed.inject(TranslateService);
    translate.setTranslation('fr', {
      propertyRadiusFilter: {
        chip: 'Rayon : {{radius}} km',
        removeFilter: 'Supprimer le filtre {{label}}',
        invalidCenter: 'Saisissez le nom d’une localité prise en charge',
      },
    });
    await new Promise<void>((resolve, reject) => {
      translate.use('fr').subscribe({ next: () => resolve(), error: reject });
    });

    fixture = TestBed.createComponent(PropertiesSearchComponent);
    component = fixture.componentInstance;
    component.setViewMode('grid');

    fixture.detectChanges();
    await fixture.whenStable();
  });

  it('applique le style partagé à tous les sélecteurs et conserve les filtres à la recherche', () => {
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const element: HTMLElement = fixture.nativeElement;
    element.querySelector<HTMLButtonElement>('.search-results__filter-button')!.click();
    fixture.detectChanges();

    const selects = [...element.querySelectorAll('select')];
    expect(selects).toHaveLength(6);
    for (const select of selects) {
      expect(select.parentElement?.matches('.ui-select')).toBe(true);
      expect(select.parentElement?.querySelector('.ui-select__chevron')).not.toBeNull();
    }

    const province = element.querySelector<HTMLInputElement>(
      '.advanced-filters__province input[value="1"]',
    );

    expect(province).not.toBeNull();

    province!.click();

    fixture.detectChanges();

    const values = {
      propertyType: 'house',
      budgetMax: '250000',
      bedrooms: '3',
      etatId: '2',
    };
    for (const [name, value] of Object.entries(values)) {
      const select = element.querySelector<HTMLSelectElement>(`select[formControlName="${name}"]`)!;
      select.value = value;
      select.dispatchEvent(new Event('change', { bubbles: true }));
    }

    const speed = element.querySelector<HTMLInputElement>('#search-internet-speed')!;
    speed.value = '30.5';
    speed.dispatchEvent(new Event('input', { bubbles: true }));
    fixture.detectChanges();
    expect(element.querySelector('.search-results__coverage-note')).toBeNull();

    element.querySelector<HTMLButtonElement>('.search-results__submit-button')!.click();
    expect(navigate).toHaveBeenLastCalledWith(
      [],
      expect.objectContaining({
        queryParams: expect.objectContaining({
          ...values,
          provinceId: [1],
          etatId: 2,
          debitInternetMinMbps: 30.5,
          page: null,
        }),
      }),
    );
  });

  it('restaure le débit depuis l’URL et le retire seul lors de la suppression de sa pastille', async () => {
    const router = TestBed.inject(Router);
    const search = vi.spyOn(TestBed.inject(PropertySearchService), 'search');
    const element: HTMLElement = fixture.nativeElement;

    await router.navigateByUrl('/?debitInternetMinMbps=30.5&garage=true&page=2');
    fixture.detectChanges();

    expect(search).toHaveBeenLastCalledWith(
      expect.objectContaining({ debitInternetMinMbps: 30.5, garage: true, page: 2 }),
    );
    expect(element.querySelector<HTMLInputElement>('#search-internet-speed')?.value).toBe('30.5');
    expect(element.querySelector('.search-results__coverage-note')?.textContent).toContain(
      'Certains biens peuvent être absents des résultats',
    );
    const chip = element.querySelector<HTMLButtonElement>(
      '[aria-label="Supprimer le filtre Internet ≥ 30,5 Mbit/s"]',
    )!;
    chip.click();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(router.url).toBe('/?garage=true');
    expect(search.mock.lastCall?.[0]).not.toHaveProperty('debitInternetMinMbps');
    expect(element.querySelector<HTMLInputElement>('#search-internet-speed')?.value).toBe('');
    expect(element.querySelector('.search-results__coverage-note')).toBeNull();

    await router.navigateByUrl('/?debitInternetMinMbps=0&garage=true&tri=prix-asc');
    fixture.detectChanges();
    expect(search.mock.lastCall?.[0]?.debitInternetMinMbps).toBe(0);

    element.querySelector<HTMLButtonElement>('.search-results__clear-link')!.click();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(router.url).toBe('/?tri=prix-asc');
    expect(element.querySelector<HTMLInputElement>('#search-internet-speed')?.value).toBe('');
  });

  it('affiche une erreur et conserve la recherche actuelle si le seuil est négatif', () => {
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const element: HTMLElement = fixture.nativeElement;
    element.querySelector<HTMLButtonElement>('.search-results__filter-button')!.click();
    fixture.detectChanges();

    const speed = element.querySelector<HTMLInputElement>('#search-internet-speed')!;
    speed.value = '-5';
    speed.dispatchEvent(new Event('input', { bubbles: true }));
    element.querySelector<HTMLButtonElement>('.search-results__submit-button')!.click();
    fixture.detectChanges();

    expect(element.querySelector('#search-internet-error')?.textContent).toContain(
      'positif ou nul',
    );
    expect(navigate).not.toHaveBeenCalled();
  });

  it('transmet le tri sélectionné dans les paramètres de recherche', () => {
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const element: HTMLElement = fixture.nativeElement;
    const select = element.querySelector<HTMLSelectElement>('#properties-sort')!;
    select.value = 'prix-asc';
    select.dispatchEvent(new Event('change', { bubbles: true }));

    expect(navigate).toHaveBeenLastCalledWith(
      [],
      expect.objectContaining({
        queryParams: { tri: 'prix-asc', page: null },
      }),
    );
  });

  it('attend la fin du défilement avant de mettre en évidence le bien dans la liste', () => {
    component.results.set([{
      id: 8,
      title: 'Maison à Namur',
      price: 250000,
      city: 'Namur',
      postalCode: '5000',
      addressVisibility: 'full',
      imageUrl: '/test/house.png',
      transactionType: 'sale',
      isVisit360: false,
      bedrooms: 3,
      bathrooms: 1,
      areaM2: 100,
      addressConfidential: false,
      position: { latitude: 50.46, longitude: 4.87 },
    }]);
    component.selectPropertyFromMap(8);
    component.setViewMode('list');
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;
    const item = element.querySelector<HTMLElement>('#property-result-8')!;
    const link = element.querySelector<HTMLAnchorElement>('.search-results__preview-link')!;
    const cancel = vi.fn();
    const animate = vi.fn().mockReturnValue({ cancel });
    const scrollIntoView = vi.fn();
    Object.assign(item, { scrollIntoView, animate });

    link.click();
    fixture.detectChanges();

    expect(scrollIntoView).toHaveBeenCalledWith(expect.objectContaining({ block: 'center', behavior: 'smooth' }));
    expect(animate).not.toHaveBeenCalled();

    element.ownerDocument.dispatchEvent(new Event('scrollend'));
    expect(element.ownerDocument.activeElement).toBe(item);
    expect(animate).toHaveBeenCalledWith(
      expect.arrayContaining([expect.objectContaining({ offset: 0.625 })]),
      { duration: 800 },
    );
    expect(component.selectedPropertyId()).toBe(8);
    expect(item.classList.contains('search-results__item--selected')).toBe(false);
    expect(item.querySelector('.search-card--selected')).toBeNull();

    link.click();
    expect(cancel).toHaveBeenCalledOnce();
    expect(animate).toHaveBeenCalledTimes(1);
    element.ownerDocument.dispatchEvent(new Event('scrollend'));
    expect(animate).toHaveBeenCalledTimes(2);
  });
  it('restaure le rayon depuis l’URL et recherche au-delà de la commune', async () => {
    const router = TestBed.inject(Router);
    const search = vi.spyOn(TestBed.inject(PropertySearchService), 'search');
    const element: HTMLElement = fixture.nativeElement;

    await router.navigateByUrl('/?location=Li%C3%A8ge&radiusKm=25&garage=true');
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(component.selectedRadiusKm()).toBe(25);
    expect(component.searchArea()?.radiusKm).toBe(25);
    expect(element.querySelector<HTMLSelectElement>('#search-radius')?.selectedOptions[0]?.textContent?.trim()).toBe('+ 25 km');
    expect(search.mock.lastCall?.[0]).toMatchObject({ garage: true, taillePage: 50 });
    expect(search.mock.lastCall?.[0]).not.toHaveProperty('localite');
    expect(search.mock.lastCall?.[0]).not.toHaveProperty('codePostal');

    const chip = element.querySelector<HTMLButtonElement>('[aria-label="Supprimer le filtre Rayon : 25 km"]')!;
    expect(chip).not.toBeNull();
    chip.click();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(component.selectedRadiusKm()).toBeNull();
    expect(router.url).not.toContain('radiusKm');
    expect(search.mock.lastCall?.[0]).toMatchObject({ localite: 'Liège', garage: true });
  });

  it('retire aussi le rayon quand la localité est supprimée', async () => {
    const router = TestBed.inject(Router);
    const element: HTMLElement = fixture.nativeElement;

    await router.navigateByUrl('/?location=Li%C3%A8ge&radiusKm=25&garage=true');
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    element.querySelector<HTMLButtonElement>('[aria-label="Supprimer le filtre Localité : Liège"]')!.click();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(router.url).toBe('/?garage=true');
    expect(component.searchArea()).toBeNull();
  });

  it('utilise le repère du référentiel pour une commune saisie avec son code postal', async () => {
    const service = TestBed.inject(PropertySearchService);
    const findCenter = vi.spyOn(service, 'findMunicipalityCenter')
      .mockReturnValue(of({ latitude: 50.82162, longitude: 4.52434 }));
    const search = vi.spyOn(service, 'search');

    await TestBed.inject(Router).navigateByUrl('/?location=Tervuren%20(3080)&radiusKm=25');
    await fixture.whenStable();

    expect(findCenter).toHaveBeenLastCalledWith({ localite: 'Tervuren', codePostal: '3080' });
    expect(component.searchArea()).toEqual({
      center: { latitude: 50.82162, longitude: 4.52434 },
      radiusKm: 25,
    });
    expect(search.mock.lastCall?.[0]).not.toHaveProperty('codePostal');
  });

  it('accepte une recherche à 25 km de Liège (4000) depuis le formulaire', async () => {
    const element: HTMLElement = fixture.nativeElement;
    element.querySelector<HTMLButtonElement>('.search-results__filter-button')!.click();
    fixture.detectChanges();

    const location = element.querySelector<HTMLInputElement>('input[formControlName="location"]')!;
    location.value = 'Liège (4000)';
    location.dispatchEvent(new Event('input', { bubbles: true }));
    const radius = element.querySelector<HTMLSelectElement>('#search-radius')!;
    radius.value = [...radius.options].find((option) => option.textContent?.trim() === '+ 25 km')!.value;
    radius.dispatchEvent(new Event('change', { bubbles: true }));
    element.querySelector<HTMLButtonElement>('.search-results__submit-button')!.click();
    await fixture.whenStable();

    expect(component.searchArea()?.radiusKm).toBe(25);
    expect(component.appliedRadiusInvalid()).toBe(false);
  });

  it('n’interroge pas les biens avec un rayon sans centre valide', async () => {
    const search = vi.spyOn(TestBed.inject(PropertySearchService), 'search');
    const router = TestBed.inject(Router);

    await router.navigateByUrl('/?radiusKm=25');
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(component.appliedRadiusInvalid()).toBe(true);
    expect(search).not.toHaveBeenCalled();
    expect(fixture.nativeElement.querySelector('.search-results__radius-error')).not.toBeNull();
  });

  it('restaure les provinces cochées après navigation', async () => {
    await TestBed.inject(Router).navigateByUrl('/?provinceId=1');
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    const input = fixture.nativeElement.querySelector('.advanced-filters__province input[value="1"]') as HTMLInputElement;
    expect(input.checked).toBe(true);
  });
});

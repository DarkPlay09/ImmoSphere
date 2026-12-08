import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of } from 'rxjs';

import { environment } from '../../../../../../environments/environments';
import { PropertySearchOptionsService } from '../../../../shared/properties/data-access/property-search-options.service';
import { PublishPropertyApiService } from '../../data-access/publish-property-api.service';
import { LocationComponent } from './location.component';

describe('LocationComponent', () => {
  let fixture: ComponentFixture<LocationComponent>;
  let component: LocationComponent;
  let http: HttpTestingController;

  const suggestionsUrl = `${environment.apiUrl}/api/adresses/suggestions`;

  const draft = {
    id: 42,
    statutPublication: 'Brouillon' as const,
    typeBienId: 1,
    typeTransactionId: 11,
    typeConfigurationId: 22,
    rue: 'Quai de la Meuse',
    numero: '48',
    boite: null,
    codePostal: '4000',
    localite: 'Liège',
    provinceId: 6,
    adresseConfidentielle: true,
  };

  const publishApi = {
    getDraft: vi.fn(() => of(draft)),
    updateDraft: vi.fn(() => of(void 0)),
  };

  const optionsService = {
    getOptions: vi.fn(() =>
      of({
        typesBiens: [],
        typesTransactions: [],
        typesConfiguration: [],
        pebs: [],
        etats: [],
        provinces: [{ id: 6, libelle: 'Liège' }],
      }),
    ),
  };

  const router = {
    navigate: vi.fn(() => Promise.resolve(true)),
  };

  beforeEach(async () => {
    vi.clearAllMocks();

    await TestBed.configureTestingModule({
      imports: [LocationComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideTranslateService(),
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({ id: '42' }) } },
        },
        { provide: Router, useValue: router },
        { provide: PropertySearchOptionsService, useValue: optionsService },
        { provide: PublishPropertyApiService, useValue: publishApi },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(LocationComponent);
    component = fixture.componentInstance;
    http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
  });

  afterEach(() => {
    http.verify();
    vi.useRealTimers();
  });

  it('charge le brouillon et les provinces dans le formulaire', () => {
    expect(publishApi.getDraft).toHaveBeenCalledWith(42);
    expect(component.form.getRawValue()).toEqual({
      rue: 'Quai de la Meuse',
      numero: '48',
      boite: '',
      codePostal: '4000',
      localite: 'Liège',
      provinceId: 6,
      adresseConfidentielle: true,
    });
    expect(component.provinces()).toEqual([{ id: 6, libelle: 'Liège' }]);
  });

  it('propose les rues après la saisie et mémorise celle sélectionnée', () => {
    vi.useFakeTimers();
    const { codePostal, rue } = component.form.controls;
    vi.advanceTimersByTime(300);
    http.expectNone((request) => request.url === suggestionsUrl);

    codePostal.setValue('5380');
    rue.setValue(' Trou ');
    vi.advanceTimersByTime(299);
    http.expectNone((request) => request.url === suggestionsUrl);
    vi.advanceTimersByTime(1);
    const requete = http.expectOne((request) => request.url === suggestionsUrl);
    expect(requete.request.method).toBe('GET');
    expect(requete.request.params.get('codePostal')).toBe('5380');
    expect(requete.request.params.get('rue')).toBe('Trou');
    expect(requete.request.params.get('langue')).toBe('fr');
    requete.flush([
      {
        identifiantRueBest: 'best/rue/1',
        rue: 'Rue du Trou du Sart',
        codePostal: '5380',
        commune: 'Fernelmont',
      },
    ]);

    fixture.detectChanges();
    const bouton = (fixture.nativeElement as HTMLElement).querySelector<HTMLButtonElement>(
      '.street-suggestions button',
    );
    expect(bouton?.textContent).toContain('Fernelmont');
    bouton?.click();
    expect(rue.value).toBe('Rue du Trou du Sart');
    expect(component.identifiantRueBest()).toBe('best/rue/1');
    vi.advanceTimersByTime(300);
    http.expectNone((request) => request.url === suggestionsUrl);

    codePostal.setValue('538');
    expect(component.identifiantRueBest()).toBeNull();
    vi.advanceTimersByTime(300);
    http.expectNone((request) => request.url === suggestionsUrl);
  });

  it('annule une recherche devenue obsolète et reprend après une erreur', () => {
    vi.useFakeTimers();
    const { rue } = component.form.controls;
    rue.setValue('Tr');
    vi.advanceTimersByTime(300);
    const ancienneRequete = http.expectOne((request) => request.url === suggestionsUrl);

    rue.setValue('Trou');
    expect(ancienneRequete.cancelled).toBe(true);
    vi.advanceTimersByTime(300);
    http.expectOne((request) => request.url === suggestionsUrl).flush(null, {
      status: 503,
      statusText: 'Service Unavailable',
    });
    expect(component.suggestionsRues()).toEqual({ statut: 'indisponible' });

    rue.setValue('Trou du');
    vi.advanceTimersByTime(300);
    http.expectOne((request) => request.url === suggestionsUrl).flush([]);
    expect(component.suggestionsRues()).toEqual({ statut: 'resultats', rues: [] });
  });

  it('enregistre l’adresse en conservant les données des étapes précédentes', () => {
    component.form.patchValue({
      rue: ' Rue des Guillemins ',
      numero: ' 12 ',
      boite: ' B2 ',
      adresseConfidentielle: false,
    });

    component.saveDraft();

    expect(publishApi.updateDraft).toHaveBeenCalledWith(
      42,
      expect.objectContaining({
        typeBienId: 1,
        typeTransactionId: 11,
        typeConfigurationId: 22,
        rue: 'Rue des Guillemins',
        numero: '12',
        boite: 'B2',
        codePostal: '4000',
        localite: 'Liège',
        provinceId: 6,
        adresseConfidentielle: false,
      }),
    );
    expect(component.saveSucceeded()).toBe(true);
  });

  it('refuse l’enregistrement lorsque le code postal belge est invalide', () => {
    component.form.patchValue({ codePostal: '400' });

    component.saveDraft();

    expect(publishApi.updateDraft).not.toHaveBeenCalled();
    expect(component.form.controls.codePostal.hasError('pattern')).toBe(true);
  });

  it('revient à la première étape avec le même brouillon', () => {
    component.backToPropertyType();

    expect(router.navigate).toHaveBeenCalledWith(['/publier-un-bien'], {
      queryParams: { draftId: 42 },
    });
  });

  it('ouvre les caractéristiques après avoir enregistré la localisation', () => {
    component.saveDraft(true);

    expect(router.navigate).toHaveBeenCalledWith(['/publier-un-bien', 42, 'caracteristiques']);
  });
});

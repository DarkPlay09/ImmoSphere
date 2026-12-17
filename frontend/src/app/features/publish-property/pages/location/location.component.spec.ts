import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of, Subject, throwError } from 'rxjs';

import { environment } from '../../../../../../environments/environments';
import type { AdresseBest } from '../../../../shared/adresses/data-access/adresse-api.service';
import { PropertySearchOptionsService } from '../../../../shared/properties/data-access/property-search-options.service';
import { PublishPropertyApiService } from '../../data-access/publish-property-api.service';
import { LocationComponent } from './location.component';

describe('LocationComponent', () => {
  let fixture: ComponentFixture<LocationComponent>;
  let component: LocationComponent;
  let http: HttpTestingController;

  const suggestionsUrl = `${environment.apiUrl}/api/adresses/suggestions`;
  const confirmationUrl = `${environment.apiUrl}/api/adresses/confirmer`;
  const adresseBest: AdresseBest = {
    identifiantBest: 'best/adresse/1',
    rue: 'Quai de la Meuse',
    numero: '48',
    boite: null,
    codePostal: '4000',
    localite: 'Liège',
    commune: 'Liège',
    province: 'Liège',
    coordonnees: { latitude: 50.63, longitude: 5.57 },
  };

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
    getDraft: vi.fn<PublishPropertyApiService['getDraft']>(() => of(draft)),
    updateDraft: vi.fn<PublishPropertyApiService['updateDraft']>(() => of(void 0)),
    enregistrerAdresse: vi.fn<PublishPropertyApiService['enregistrerAdresse']>(() => of(adresseBest)),
  };

  const optionsService = {
    getOptions: vi.fn(() =>
      of({
        typesBiens: [],
        typesTransactions: [],
        typesConfiguration: [],
        pebs: [],
        etats: [],
        provinces: [
          { id: 6, libelle: 'Liège' },
          { id: 7, libelle: 'Namur' },
        ],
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
    expect(component.provinces()).toEqual([
      { id: 6, libelle: 'Liège' },
      { id: 7, libelle: 'Namur' },
    ]);
  });

  it('vérifie l’adresse dès que les champs nécessaires sont remplis et revérifie après une modification', () => {
    vi.useFakeTimers();
    component.form.controls.numero.setValue('');
    vi.advanceTimersByTime(500);
    http.expectNone(confirmationUrl);

    component.form.controls.numero.setValue('48');
    vi.advanceTimersByTime(499);
    http.expectNone(confirmationUrl);
    vi.advanceTimersByTime(1);
    const ancienneRequete = http.expectOne(confirmationUrl);

    component.form.controls.numero.setValue('50');
    expect(ancienneRequete.cancelled).toBe(true);
    vi.advanceTimersByTime(500);
    const requete = http.expectOne(confirmationUrl);
    expect(requete.request.body.numero).toBe('50');
    const adresse = { ...adresseBest, numero: '50' };
    requete.flush(adresse);
    expect(component.confirmationAdresse()).toEqual({ statut: 'confirmee', adresse });
    expect(publishApi.updateDraft).not.toHaveBeenCalled();
    expect(router.navigate).not.toHaveBeenCalled();
  });

  it('vérifie automatiquement un brouillon prérempli qui n’a pas encore été confirmé', () => {
    vi.useFakeTimers();
    component.loadDraft();

    vi.advanceTimersByTime(500);
    const requete = http.expectOne(confirmationUrl);
    expect(requete.request.body).toMatchObject({ rue: draft.rue, numero: draft.numero, codePostal: draft.codePostal });
    requete.flush(adresseBest);
    expect(component.confirmationAdresse()).toEqual({ statut: 'confirmee', adresse: adresseBest });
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
        province: 'Namur',
      },
    ]);

    fixture.detectChanges();
    const bouton = (fixture.nativeElement as HTMLElement).querySelector<HTMLButtonElement>(
      '.street-suggestions button',
    );
    expect(bouton?.textContent).toContain('Fernelmont');
    bouton?.click();
    expect(rue.value).toBe('Rue du Trou du Sart');
    expect(component.form.controls.localite.value).toBe('Fernelmont');
    expect(component.form.controls.provinceId.value).toBe(7);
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

  it('vérifie la rue choisie, affiche l’adresse officielle et invalide le résultat si le numéro change', () => {
    component.selectionnerRue({
      identifiantRueBest: 'best/rue/1',
      rue: adresseBest.rue,
      codePostal: adresseBest.codePostal,
      commune: adresseBest.commune,
      province: adresseBest.province,
    });
    component.form.controls.localite.setValue('');
    expect(fixture.nativeElement.querySelector('.address-confirmation__suggest')).toBeNull();
    component.verifierAdresse();

    const requete = http.expectOne(confirmationUrl);
    expect(requete.request.method).toBe('POST');
    expect(requete.request.body).toEqual({
      rue: null,
      identifiantRueBest: 'best/rue/1',
      numero: '48',
      boite: null,
      codePostal: '4000',
      langue: 'fr',
    });
    requete.flush(adresseBest);
    fixture.detectChanges();

    expect(component.confirmationAdresse()).toEqual({ statut: 'confirmee', adresse: adresseBest });
    expect(component.form.controls.localite.value).toBe('Liège');
    expect(component.form.controls.provinceId.value).toBe(6);
    expect(fixture.nativeElement.querySelector('.address-confirmation__suggest')).toBeNull();
    expect(fixture.nativeElement.querySelector('.address-confirmation__status').textContent).toContain(
      'Quai de la Meuse 48',
    );
    expect(publishApi.updateDraft).not.toHaveBeenCalled();

    component.form.controls.numero.setValue('50');
    expect(component.confirmationAdresse()).toEqual({ statut: 'repos' });
  });

  it('permet de choisir et vérifier une correspondance quand la saisie manuelle est ambiguë', () => {
    const autreAdresse = {
      ...adresseBest,
      identifiantBest: 'best/adresse/2',
      boite: '2',
      codePostal: '5380',
      localite: 'Fernelmont',
      commune: 'Fernelmont',
      province: 'Namur',
    };
    component.verifierAdresse();

    const requete = http.expectOne(confirmationUrl);
    expect(requete.request.body).toMatchObject({ rue: 'Quai de la Meuse', identifiantRueBest: null });
    requete.flush(
      { code: 'adresse_ambigue', correspondances: [adresseBest, autreAdresse] },
      { status: 409, statusText: 'Conflict' },
    );

    fixture.detectChanges();
    expect(publishApi.updateDraft).not.toHaveBeenCalled();
    expect(router.navigate).not.toHaveBeenCalled();
    const element = fixture.nativeElement as HTMLElement;
    const bouton = element.querySelector<HTMLButtonElement>('.address-confirmation__suggest')!;
    const liste = element.querySelector<HTMLUListElement>('.address-confirmation__choices')!;
    expect(bouton.getAttribute('aria-expanded')).toBe('false');
    expect(liste.hidden).toBe(true);
    bouton.click();
    fixture.detectChanges();
    expect(bouton.getAttribute('aria-expanded')).toBe('true');
    expect(liste.hidden).toBe(false);
    const choix = liste.querySelectorAll<HTMLButtonElement>('button');
    expect(choix.length).toBe(2);
    choix[1].click();
    const requeteChoix = http.expectOne(`${confirmationUrl}-par-identifiant`);
    expect(requeteChoix.request.body).toEqual({ identifiantBest: 'best/adresse/2', langue: 'fr' });
    requeteChoix.flush(autreAdresse);
    fixture.detectChanges();
    expect(component.confirmationAdresse()).toEqual({ statut: 'confirmee', adresse: autreAdresse });
    expect(component.form.controls.localite.value).toBe('Fernelmont');
    expect(component.form.controls.provinceId.value).toBe(7);
    expect(element.querySelector('.address-confirmation__suggest')).toBeNull();
  });

  it.each([
    [422, 'adresse_introuvable', 'introuvable'],
    [422, 'coordonnees_indisponibles', 'coordonneesIndisponibles'],
    [503, 'service_adresses_indisponible', 'indisponible'],
  ])('affiche le résultat approprié pour une erreur %s %s', (status, code, statut) => {
    component.verifierAdresse();
    http.expectOne(confirmationUrl).flush({ code }, { status, statusText: 'Erreur' });
    expect(component.confirmationAdresse()).toEqual({ statut });
    expect(component.form.controls.rue.value).toBe(draft.rue);
  });

  it('annule une vérification en cours si la boîte est modifiée', () => {
    component.verifierAdresse();
    const requete = http.expectOne(confirmationUrl);

    component.form.controls.boite.setValue('2');
    expect(requete.cancelled).toBe(true);
    expect(component.confirmationAdresse()).toEqual({ statut: 'repos' });
  });

  it.each([
    ['boite 12', '12'],
    [' Boîte 012 ', '012'],
    ['bte. 5', '5'],
    ['B12', '12'],
    ['Bus 12', '12'],
    ['aanvulling: 12', '12'],
    ['Box 12', '12'],
    ['UNIT 12', '12'],
    ['Apt. 12', '12'],
    ['Apartment 12', '12'],
    ['Zusatz 12', '12'],
    ['Briefkasten 12', '12'],
    ['Wohnung 12', '12'],
    [' 2A ', '2A'],
    ['   ', null],
  ])('normalise la boîte %j pour la vérifier et la sauvegarder', (saisie, attendue) => {
    component.form.controls.boite.setValue(saisie);
    component.verifierAdresse();
    const requete = http.expectOne(confirmationUrl);
    expect(requete.request.body.boite).toBe(attendue);
    requete.flush({ ...adresseBest, boite: attendue });

    component.saveDraft();
    expect(publishApi.updateDraft).toHaveBeenCalledWith(
      42,
      expect.objectContaining({ boite: attendue }),
    );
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
        boite: '2',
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

  it('enregistre un brouillon sans adresse ni province', () => {
    component.form.patchValue({ rue: '', numero: '', codePostal: '', localite: '', provinceId: null });
    component.saveDraft();

    expect(publishApi.updateDraft).toHaveBeenCalledWith(
      42,
      expect.objectContaining({ rue: '', numero: '', codePostal: '', localite: '', provinceId: null }),
    );
    http.expectNone(confirmationUrl);
  });

  it('revient à la première étape avec le même brouillon', () => {
    component.backToPropertyType();

    expect(router.navigate).toHaveBeenCalledWith(['/publier-un-bien'], {
      queryParams: { draftId: 42 },
    });
  });

  it('ouvre les étapes depuis la barre en conservant le brouillon', () => {
    const element = fixture.nativeElement as HTMLElement;
    const etapes = element.querySelectorAll<HTMLButtonElement>('.stepper__item');

    expect(etapes[1].getAttribute('aria-current')).toBe('step');
    expect(etapes[1].disabled).toBe(true);

    etapes[0].click();
    expect(router.navigate).toHaveBeenLastCalledWith(['/publier-un-bien'], {
      queryParams: { draftId: 42 },
    });

    etapes[3].click();
    expect(router.navigate).toHaveBeenLastCalledWith(['/publier-un-bien', 42, 'presentation']);
  });

  it('vérifie et enregistre automatiquement une adresse non ambiguë avant de continuer', () => {
    component.saveDraft(true);
    expect(publishApi.updateDraft).not.toHaveBeenCalled();
    expect(router.navigate).not.toHaveBeenCalled();
    http.expectOne(confirmationUrl).flush(adresseBest);

    expect(publishApi.enregistrerAdresse).toHaveBeenCalledWith(42, adresseBest.identifiantBest, 'fr');
    expect(router.navigate).toHaveBeenCalledWith(['/publier-un-bien', 42, 'caracteristiques']);
  });

  it('conserve le passage à l’étape suivante si le service d’adresses est indisponible', () => {
    component.saveDraft(true);
    http.expectOne(confirmationUrl).flush(
      { code: 'service_adresses_indisponible' },
      { status: 503, statusText: 'Service indisponible' },
    );
    expect(publishApi.enregistrerAdresse).not.toHaveBeenCalled();
    expect(router.navigate).toHaveBeenCalledWith(['/publier-un-bien', 42, 'caracteristiques']);
  });

  it('enregistre l’adresse officielle après le brouillon et attend le résultat avant de continuer', () => {
    const sauvegardeBrouillon = new Subject<void>();
    const sauvegardeAdresse = new Subject<AdresseBest>();
    publishApi.updateDraft.mockReturnValueOnce(sauvegardeBrouillon);
    publishApi.enregistrerAdresse.mockReturnValueOnce(sauvegardeAdresse);
    const adresse = { ...adresseBest, boite: '2' };
    component.verifierAdresse();
    http.expectOne(confirmationUrl).flush(adresse);

    component.saveDraft(true);
    expect(publishApi.updateDraft).toHaveBeenCalledWith(42, expect.objectContaining({ boite: '2' }));
    expect(publishApi.enregistrerAdresse).not.toHaveBeenCalled();
    sauvegardeBrouillon.next();
    sauvegardeBrouillon.complete();

    expect(publishApi.enregistrerAdresse).toHaveBeenCalledWith(42, adresse.identifiantBest, 'fr');
    expect(router.navigate).not.toHaveBeenCalled();
    sauvegardeAdresse.next(adresse);
    sauvegardeAdresse.complete();

    expect(component.form.controls.boite.value).toBe('2');
    expect(component.confirmationAdresse()).toEqual({ statut: 'enregistree', adresse });
    expect(component.saveSucceeded()).toBe(true);
    expect(router.navigate).toHaveBeenCalledWith(['/publier-un-bien', 42, 'caracteristiques']);
  });

  it('conserve le choix BeSt et permet de réessayer après une sauvegarde partielle', () => {
    publishApi.enregistrerAdresse.mockReturnValueOnce(throwError(() => new Error('Service indisponible')));
    component.verifierAdresse();
    http.expectOne(confirmationUrl).flush(adresseBest);

    component.saveDraft(true);

    expect(component.submitError()).toBe('adresse');
    expect(component.confirmationAdresse()).toEqual({ statut: 'confirmee', adresse: adresseBest });
    expect(component.saving()).toBe(false);
    expect(router.navigate).not.toHaveBeenCalled();

    component.saveDraft(true);

    expect(publishApi.enregistrerAdresse).toHaveBeenCalledTimes(2);
    expect(component.saveSucceeded()).toBe(true);
    expect(router.navigate).toHaveBeenCalledWith(['/publier-un-bien', 42, 'caracteristiques']);
  });

  it('restaure l’adresse confirmée à la réouverture et conserve la boîte officielle', () => {
    const adresseDuServeur = { ...draft, boite: 'B12', identifiantAdresseBest: adresseBest.identifiantBest };
    publishApi.getDraft.mockReturnValueOnce(of(adresseDuServeur));
    component.loadDraft();

    expect(component.confirmationAdresse()).toMatchObject({
      statut: 'enregistree',
      adresse: { identifiantBest: adresseBest.identifiantBest, boite: 'B12' },
    });
    component.saveDraft();
    expect(publishApi.enregistrerAdresse).not.toHaveBeenCalled();
    const corps = publishApi.updateDraft.mock.lastCall?.[1];
    expect(corps).toMatchObject({ boite: 'B12' });
    expect(corps).not.toHaveProperty('identifiantAdresseBest');

    component.form.controls.boite.setValue('13');
    expect(component.confirmationAdresse()).toEqual({ statut: 'repos' });
  });
});

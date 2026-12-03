import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of } from 'rxjs';

import { PropertySearchOptionsService } from '../../../../shared/properties/data-access/property-search-options.service';
import { PublishPropertyApiService } from '../../data-access/publish-property-api.service';
import { LocationComponent } from './location.component';

describe('LocationComponent', () => {
  let fixture: ComponentFixture<LocationComponent>;
  let component: LocationComponent;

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
    fixture.detectChanges();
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

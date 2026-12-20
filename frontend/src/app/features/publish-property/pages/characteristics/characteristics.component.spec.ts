import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of } from 'rxjs';

import { PropertySearchOptionsService } from '../../../../shared/properties/data-access/property-search-options.service';
import { PublishPropertyApiService } from '../../data-access/publish-property-api.service';
import { CharacteristicsComponent } from './characteristics.component';

describe('CharacteristicsComponent', () => {
  let fixture: ComponentFixture<CharacteristicsComponent>;
  let component: CharacteristicsComponent;

  const draft = {
    id: 42,
    statutPublication: 'Brouillon' as const,
    typeBienId: 1,
    typeTransactionId: 11,
    rue: 'Quai de la Meuse',
    numero: '48',
    codePostal: '4000',
    localite: 'Liège',
    provinceId: 6,
    adresseConfidentielle: true,
    surfaceHabitable: 145,
    surfaceTerrain: 420,
    nombreChambres: 3,
    nombreSallesDeBain: 2,
    nombreToilettes: 2,
    nombreEtages: 2,
    etage: 1,
    garage: true,
    parking: true,
    jardin: true,
    terrasse: true,
    pebBienId: 4,
    consommationEnergie: 142,
    numeroPeb: '20260315-004812',
    typeChauffageId: 3,
  };

  const publishApi = {
    getDraft: vi.fn(() => of(draft)),
    updateDraft: vi.fn(() => of(void 0)),
    uploadPeb: vi.fn(() => of({ url: '/uploads/peb/certificat.pdf' })),
    getAdditionalDocuments: vi.fn(() => of([])),
    uploadAdditionalDocument: vi.fn((_id: number, file: File) => of({
      id: file.name === 'plan.pdf' ? -1 : -2,
      nom: file.name,
      chemin: file.name,
      typeMime: file.type,
      tailleOctets: file.size,
      ordre: 0,
    })),
    deleteAdditionalDocument: vi.fn(() => of(void 0)),
  };

  const optionsService = {
    getOptions: vi.fn(() =>
      of({
        typesBiens: [],
        typesTransactions: [],
        typesConfiguration: [],
        pebs: [
          { id: 1, libelle: 'A++' },
          { id: 2, libelle: 'A+' },
          { id: 3, libelle: 'A' },
          { id: 4, libelle: 'B' },
          { id: 5, libelle: 'C' },
          { id: 6, libelle: 'D' },
          { id: 7, libelle: 'E' },
          { id: 8, libelle: 'F' },
          { id: 9, libelle: 'G' },
        ],
        etats: [{ id: 2, libelle: 'Bon état' }],
        etatsVente: [],
        provinces: [{ id: 6, libelle: 'Liège' }],
        typesChauffage: [{ id: 3, libelle: 'Gaz' }],
      }),
    ),
  };

  const router = {
    navigate: vi.fn(() => Promise.resolve(true)),
  };

  beforeEach(async () => {
    vi.clearAllMocks();
    // jsdom n'implémente pas le défilement.
    Element.prototype.scrollIntoView = vi.fn();

    await TestBed.configureTestingModule({
      imports: [CharacteristicsComponent],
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

    fixture = TestBed.createComponent(CharacteristicsComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('charge les caractéristiques et les référentiels du brouillon', () => {
    expect(publishApi.getDraft).toHaveBeenCalledWith(42);
    expect(component.form.controls.surfaceHabitable.value).toBe(145);
    expect(component.form.controls.nombreChambres.value).toBe(3);
    expect(component.form.controls.nombreEtages.value).toBe(2);
    expect(component.form.controls.etage.value).toBe(1);
    expect(component.form.controls.pebBienId.value).toBe(4);
    expect(component.heatingTypes()).toEqual([{ id: 3, libelle: 'Gaz' }]);
    expect(component.pebRegion()).toBe('wallonia');
    expect(component.regionalPebOptions().map(({ libelle }) => libelle)).toEqual([
      'A++', 'A+', 'A', 'B', 'C', 'D', 'E', 'F', 'G',
    ]);
    expect(component.form.controls.pebBienId.value).toBe(4);
  });

  it('masque la barre PEB tant que l’adresse n’est pas renseignée', () => {
    publishApi.getDraft.mockReturnValueOnce(of({ ...draft, codePostal: '', localite: '' }));
    component.loadDraft();
    fixture.detectChanges();

    expect(component.pebRegion()).toBeNull();
    expect(fixture.nativeElement.querySelector('.peb-options')).toBeNull();
    expect(fixture.nativeElement.querySelector('.peb-address-required')).not.toBeNull();
  });

  it('ne rend le chauffage obligatoire que lorsqu’un PEB est renseigné', () => {
    component.form.patchValue({
      consommationEnergie: null,
      numeroPeb: '',
      pebBienId: null,
      typeChauffageId: null,
    });

    expect(component.isHeatingRequired()).toBe(false);
    expect(component.form.controls.typeChauffageId.valid).toBe(true);

    component.form.controls.consommationEnergie.setValue(142);

    expect(component.isHeatingRequired()).toBe(true);
    expect(component.form.controls.typeChauffageId.hasError('required')).toBe(true);

    component.form.controls.typeChauffageId.setValue(3);
    expect(component.form.controls.typeChauffageId.valid).toBe(true);
  });

  it('permet d’enregistrer un brouillon avec PEB même si le chauffage manque encore', () => {
    component.form.patchValue({ consommationEnergie: 142, typeChauffageId: null });

    component.saveDraft();

    expect(publishApi.updateDraft).toHaveBeenCalledWith(
      42,
      expect.objectContaining({ consommationEnergie: 142, typeChauffageId: null }),
    );
  });

  it('incrémente et décrémente les compteurs sans passer sous zéro', () => {
    component.adjustCounter('nombreChambres', 1);
    expect(component.form.controls.nombreChambres.value).toBe(4);

    component.form.controls.nombreChambres.setValue(0);
    component.adjustCounter('nombreChambres', -1);
    expect(component.form.controls.nombreChambres.value).toBe(0);

    component.adjustCounter('etage', 1);
    expect(component.form.controls.etage.value).toBe(2);
  });

  it('enregistre les caractéristiques en conservant les étapes précédentes', () => {
    component.form.patchValue({
      surfaceHabitable: 150,
      surfaceJardin: 280,
      etatId: 2,
      typeChauffageId: 3,
    });

    component.saveDraft();

    expect(publishApi.updateDraft).toHaveBeenCalledWith(
      42,
      expect.objectContaining({
        rue: 'Quai de la Meuse',
        typeBienId: 1,
        typeTransactionId: 11,
        surfaceHabitable: 150,
        surfaceJardin: 280,
        nombreChambres: 3,
        nombreEtages: 2,
        etage: 1,
        etatId: 2,
        typeChauffageId: 3,
        consommationEnergie: 142,
      }),
    );
    expect(component.saveSucceeded()).toBe(true);
  });

  it('dépose le certificat PDF après la sauvegarde du brouillon', () => {
    const file = new File(['%PDF-1.7'], 'certificat.pdf', { type: 'application/pdf' });
    const input = document.createElement('input');
    Object.defineProperty(input, 'files', { value: [file] });

    component.onPebFileSelected({ target: input } as unknown as Event);
    component.saveDraft();

    expect(publishApi.uploadPeb).toHaveBeenCalledWith(42, file);
    expect(component.existingPebFileName()).toBe('certificat.pdf');
  });

  it('refuse un certificat qui ne contient pas un PDF', () => {
    const file = new File(['image'], 'certificat.png', { type: 'image/png' });
    const input = document.createElement('input');
    Object.defineProperty(input, 'files', { value: [file] });

    component.onPebFileSelected({ target: input } as unknown as Event);

    expect(component.selectedPebFile()).toBeNull();
    expect(component.fileErrorKey()).toBe('publishProperty.featuresStep.errors.pebFormat');
  });

  it('ajoute plusieurs documents PDF et permet de les retirer localement', () => {
    const files = [
      new File(['%PDF-1.7'], 'plan.pdf', { type: 'application/pdf' }),
      new File(['%PDF-1.7'], 'certificat-eau.pdf', { type: 'application/pdf' }),
    ];
    const input = document.createElement('input');
    Object.defineProperty(input, 'files', { value: files });

    component.onAdditionalDocumentsSelected({ target: input } as unknown as Event);

    expect(publishApi.uploadAdditionalDocument).toHaveBeenCalledTimes(2);
    expect(component.additionalDocuments().map((item) => item.nom)).toEqual([
      'plan.pdf',
      'certificat-eau.pdf',
    ]);

    component.deleteAdditionalDocument(-1);
    expect(publishApi.deleteAdditionalDocument).toHaveBeenCalledWith(42, -1);
    expect(component.additionalDocuments().map((item) => item.nom)).toEqual(['certificat-eau.pdf']);
  });

  it('bloque l’ajout au-delà de 20 documents', () => {
    component.additionalDocuments.set(Array.from({ length: 20 }, (_, index) => ({
      id: index + 1,
      nom: `document-${index + 1}.pdf`,
      chemin: `/documents/${index + 1}.pdf`,
      typeMime: 'application/pdf',
      tailleOctets: 100,
      ordre: index,
    })));
    const input = document.createElement('input');
    Object.defineProperty(input, 'files', {
      value: [new File(['%PDF-1.7'], 'en-trop.pdf', { type: 'application/pdf' })],
    });

    component.onAdditionalDocumentsSelected({ target: input } as unknown as Event);

    expect(component.additionalDocumentErrorKey()).toBe(
      'publishProperty.featuresStep.documents.errors.limit',
    );
  });

  it('revient à la localisation avec le même brouillon', () => {
    component.backToLocation();

    expect(router.navigate).toHaveBeenCalledWith(['/publier-un-bien', 42, 'localisation']);
  });

  it('continue vers la présentation après avoir enregistré les caractéristiques', () => {
    component.saveDraft(true);

    expect(router.navigate).toHaveBeenCalledWith(['/publier-un-bien', 42, 'presentation']);
  });

  it('calcule automatiquement le label A++ pour une consommation négative', () => {
    component.form.controls.consommationEnergie.setValue(-1);
    fixture.detectChanges();

    expect(component.form.controls.pebBienId.value).toBe(1);
    expect(component.selectedPebLabel()).toBe('A++');
    expect(fixture.nativeElement.querySelectorAll('.peb-option--selected')).toHaveLength(1);
  });

  it('recalcule le label sans permettre de le sélectionner manuellement', () => {
    component.form.controls.consommationEnergie.setValue(40);
    fixture.detectChanges();

    expect(component.form.controls.pebBienId.value).toBe(2);
    expect(component.selectedPebLabel()).toBe('A+');
    expect(
      Array.from<HTMLElement>(fixture.nativeElement.querySelectorAll('.peb-option'))
        .every((option) => option.tagName === 'DIV'),
    ).toBe(true);

    component.form.controls.consommationEnergie.setValue(120);
    expect(component.form.controls.pebBienId.value).toBe(4);
    expect(component.selectedPebLabel()).toBe('B');
  });

  it('met à jour la barre et le label PEB lorsque la nouvelle adresse change de région', () => {
    const consumption = (fixture.nativeElement as HTMLElement)
      .querySelector<HTMLInputElement>('[formControlName="consommationEnergie"]')!;
    consumption.value = '400';
    consumption.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    expect(component.pebRegion()).toBe('wallonia');
    expect(component.form.controls.pebBienId.value).toBe(7);
    const selected = (fixture.nativeElement as HTMLElement)
      .querySelector<HTMLElement>('.peb-option--selected');
    expect(selected?.style.getPropertyValue('--peb-color')).toBe('#f97316');

    publishApi.getDraft.mockReturnValueOnce(of({
      ...draft,
      codePostal: '2000',
      localite: 'Antwerpen',
      region: 'flanders' as const,
      consommationEnergie: 400,
    }));
    component.loadDraft();
    fixture.detectChanges();

    expect(component.pebRegion()).toBe('flanders');
    expect(component.regionalPebOptions().map(({ libelle }) => libelle)).toEqual([
      'A+', 'A', 'B', 'C', 'D', 'E', 'F',
    ]);
    expect(component.form.controls.pebBienId.value).toBe(6);
    expect(component.selectedPebLabel()).toBe('D');
  });

  it('explique la différence entre le nombre d’étages et l’étage du bien', () => {
    const tooltips = fixture.nativeElement.querySelectorAll('.info-tooltip__content');

    expect(tooltips).toHaveLength(2);
  });
});

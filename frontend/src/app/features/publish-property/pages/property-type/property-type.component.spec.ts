import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of } from 'rxjs';

import { PropertySearchOptionsService } from '../../../../shared/properties/data-access/property-search-options.service';
import { PublishPropertyApiService } from '../../data-access/publish-property-api.service';
import { PropertyTypeComponent } from './property-type.component';

describe('PropertyTypeComponent', () => {
  let fixture: ComponentFixture<PropertyTypeComponent>;
  let component: PropertyTypeComponent;

  const optionsService = {
    getOptions: vi.fn(() =>
      of({
        typesBiens: [
          { id: 2, libelle: 'Appartement' },
          { id: 1, libelle: 'Maison' },
        ],
        typesTransactions: [
          { id: 12, libelle: 'Location' },
          { id: 11, libelle: 'Vente' },
        ],
        typesConfiguration: [
          { id: 21, libelle: '2 façades' },
          { id: 22, libelle: '3 façades' },
        ],
        pebs: [],
        etats: [],
        provinces: [],
      }),
    ),
  };

  const publishApi = {
    createDraft: vi.fn(() => of({ id: 42, statutPublication: 'Brouillon' })),
    getDraft: vi.fn(),
    updateDraft: vi.fn(() => of(void 0)),
  };

  beforeEach(async () => {
    vi.clearAllMocks();

    await TestBed.configureTestingModule({
      imports: [PropertyTypeComponent],
      providers: [
        provideRouter([]),
        provideTranslateService(),
        { provide: PropertySearchOptionsService, useValue: optionsService },
        { provide: PublishPropertyApiService, useValue: publishApi },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(PropertyTypeComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('sélectionne par défaut la vente, la maison et la configuration trois façades', () => {
    expect(component.selectedTransactionId()).toBe(11);
    expect(component.selectedPropertyTypeId()).toBe(1);
    expect(component.selectedConfigurationId()).toBe(22);
    expect(component.shouldShowConfiguration()).toBe(true);
  });

  it('crée un brouillon avec les choix de la première étape', () => {
    component.saveDraft();

    expect(publishApi.createDraft).toHaveBeenCalledWith({
      typeBienId: 1,
      typeTransactionId: 11,
    });
    expect(publishApi.updateDraft).toHaveBeenCalledWith(42, {
      typeBienId: 1,
      typeTransactionId: 11,
      typeConfigurationId: 22,
    });
    expect(component.savedDraftId()).toBe(42);
    expect(component.saveSucceeded()).toBe(true);
  });

  it('crée le brouillon avant d’ouvrir l’étape choisie dans la barre', () => {
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const element = fixture.nativeElement as HTMLElement;
    element.querySelectorAll<HTMLButtonElement>('.stepper__item')[3].click();

    expect(publishApi.createDraft).toHaveBeenCalledOnce();
    expect(navigate).toHaveBeenCalledWith(['/publier-un-bien', 42, 'presentation']);
  });
});

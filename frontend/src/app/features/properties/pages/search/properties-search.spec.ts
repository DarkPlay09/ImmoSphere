import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { of } from 'rxjs';

import { PropertySearchOptionsService } from '../../../../shared/properties/data-access/property-search-options.service';
import { PropertySearchService } from '../../../../shared/properties/data-access/property-search.service';
import { PropertiesSearchComponent } from './properties-search';

describe('PropertiesSearchComponent', () => {
  let component: PropertiesSearchComponent;
  let fixture: ComponentFixture<PropertiesSearchComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [PropertiesSearchComponent],
      providers: [
        provideRouter([]),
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
          useValue: { search: () => of({ biens: [], total: 0, page: 1, nombrePages: 0 }) },
        },
      ],
    }).compileComponents();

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

    const values = {
      propertyType: 'house',
      budgetMax: '250000',
      bedrooms: '3',
      provinceId: '1',
      etatId: '2',
    };
    for (const [name, value] of Object.entries(values)) {
      const select = element.querySelector<HTMLSelectElement>(`select[formControlName="${name}"]`)!;
      select.value = value;
      select.dispatchEvent(new Event('change', { bubbles: true }));
    }

    element.querySelector<HTMLButtonElement>('.search-results__submit-button')!.click();
    expect(navigate).toHaveBeenLastCalledWith(
      [],
      expect.objectContaining({
        queryParams: expect.objectContaining({ ...values, provinceId: 1, etatId: 2, page: null }),
      }),
    );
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
});

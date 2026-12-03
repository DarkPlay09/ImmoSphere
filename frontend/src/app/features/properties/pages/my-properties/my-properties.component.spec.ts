import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of } from 'rxjs';

import { PropertyCommercialStatusApiService } from '../../data-access/property-commercial-status-api.service';
import { MyPropertiesComponent } from './my-properties.component';

describe('MyPropertiesComponent', () => {
  let fixture: ComponentFixture<MyPropertiesComponent>;
  let component: MyPropertiesComponent;

  const api = {
    getMyProperties: vi.fn(() =>
      of([
        {
          id: 17,
          titre: 'Brouillon de maison',
          prix: null,
          localite: null,
          typeTransaction: 'Vente',
          statutPublication: 'Brouillon' as const,
          etatCommercial: null,
          dateFinOption: null,
        },
        {
          id: 18,
          titre: 'Maison publiée',
          prix: 250000,
          localite: 'Liège',
          typeTransaction: 'Vente',
          statutPublication: 'Publiee' as const,
          etatCommercial: 'Disponible' as const,
          dateFinOption: null,
        },
      ]),
    ),
  };

  beforeEach(async () => {
    vi.clearAllMocks();
    await TestBed.configureTestingModule({
      imports: [MyPropertiesComponent],
      providers: [
        provideRouter([]),
        provideTranslateService(),
        { provide: PropertyCommercialStatusApiService, useValue: api },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(MyPropertiesComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('compte et filtre les brouillons avec les autres annonces', () => {
    expect(component.totalCount()).toBe(2);
    expect(component.draftCount()).toBe(1);
    expect(component.publishedCount()).toBe(1);

    component.selectFilter('Brouillon');

    expect(component.filteredProperties().map((property) => property.id)).toEqual([17]);
  });

  it('propose la modification partout et l’état commercial uniquement sur le bien publié', () => {
    const element = fixture.nativeElement as HTMLElement;

    expect(element.querySelectorAll('.my-properties__edit-link')).toHaveLength(2);
    expect(element.querySelectorAll('app-action-button')).toHaveLength(1);
  });
});

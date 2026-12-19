import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of } from 'rxjs';

import { PropertyCommercialStatusApiService } from '../../data-access/property-commercial-status-api.service';
import { PropertyDeleteComponent } from '../../components/property-delete/property-delete.component';
import { MyPropertiesComponent } from './my-properties.component';

describe('MyPropertiesComponent', () => {
  let fixture: ComponentFixture<MyPropertiesComponent>;
  let component: MyPropertiesComponent;

  const api = {
    deleteProperty: vi.fn(() => of(void 0)),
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
          imagePrincipale: '/uploads/biens/17/maison.jpg',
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
          imagePrincipale: null,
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
    expect(element.querySelectorAll('.my-properties__identity--link')).toHaveLength(1);
    expect(element.querySelector('.my-properties__identity--link')?.getAttribute('href')).toBe('/properties/18');

    const stateButton = element.querySelector<HTMLButtonElement>('.my-properties__commercial-button');
    expect(stateButton?.getAttribute('aria-describedby')).toBe('property-state-18');
    expect(element.querySelector('#property-state-18')?.textContent?.trim())
      .toBe('propertyCommercialStatus.descriptions.available');
  });

  it('supprime uniquement après confirmation et actualise les compteurs', () => {
    const [draft, listing] = fixture.debugElement.queryAll(By.directive(PropertyDeleteComponent))
      .map((element) => element.componentInstance as PropertyDeleteComponent);

    draft.show();
    draft.cancel();
    expect(api.deleteProperty).not.toHaveBeenCalled();

    listing.show();
    listing.confirm();

    expect(api.deleteProperty).toHaveBeenCalledExactlyOnceWith(18, false);
    expect(component.totalCount()).toBe(1);
    expect(component.publishedCount()).toBe(0);
    expect(component.draftCount()).toBe(1);
    expect(component.deletedMessage()).toBe('propertyDeletion.listing.success');
  });

  it('affiche la photo principale et conserve l’icône par défaut sans photo', () => {
    const element = fixture.nativeElement as HTMLElement;
    const cards = element.querySelectorAll<HTMLElement>('.my-properties__card');
    const image = cards[0].querySelector<HTMLImageElement>('.my-properties__icon img');

    expect(image?.src).toContain('/uploads/biens/17/maison.jpg');
    expect(image?.alt).toBe('');
    expect(cards[0].querySelector('h3')?.textContent?.trim()).toBe('Brouillon de maison');
    expect(cards[1].querySelector('.my-properties__icon .material-symbols-outlined')).not.toBeNull();
  });

  it('remplace une image impossible à charger par l’icône par défaut', () => {
    component.markImageAsFailed(17);
    fixture.detectChanges();

    const firstCard = (fixture.nativeElement as HTMLElement).querySelector('.my-properties__card');
    expect(firstCard?.querySelector('.my-properties__icon img')).toBeNull();
    expect(firstCard?.querySelector('.my-properties__icon .material-symbols-outlined')).not.toBeNull();
  });
});

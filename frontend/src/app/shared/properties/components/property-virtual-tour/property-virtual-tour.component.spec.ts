import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';

import { PropertyVirtualTourComponent } from './property-virtual-tour.component';

describe('PropertyVirtualTourComponent', () => {
  let fixture: ComponentFixture<PropertyVirtualTourComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [PropertyVirtualTourComponent],
      providers: [provideTranslateService()],
    }).compileComponents();

    fixture = TestBed.createComponent(PropertyVirtualTourComponent);
  });

  it('reçoit les vues 360 sans dépendre de la page qui l’utilise', () => {
    const views = [
      {
        libelle: 'Séjour',
        url: '/images/properties/1/360/sejour.jpg',
        ordre: 1,
        texteAlternatif: 'Vue panoramique du séjour',
        surface: 32,
      },
    ] as const;

    fixture.componentRef.setInput('views', views);
    fixture.detectChanges();

    expect(fixture.componentInstance.views()).toBe(views);
  });
});

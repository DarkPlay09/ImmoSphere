import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';

import { PropertyVirtualTourComponent } from './property-virtual-tour.component';

const { destroyViewer, viewerConstructor } = vi.hoisted(() => ({
  destroyViewer: vi.fn(),
  viewerConstructor: vi.fn(),
}));

vi.mock('@photo-sphere-viewer/core', () => ({
  Viewer: class {
    constructor(config: unknown) {
      viewerConstructor(config);
    }

    destroy(): void {
      destroyViewer();
    }
  },
}));

describe('PropertyVirtualTourComponent', () => {
  let fixture: ComponentFixture<PropertyVirtualTourComponent>;

  beforeEach(async () => {
    destroyViewer.mockClear();
    viewerConstructor.mockClear();

    await TestBed.configureTestingModule({
      imports: [PropertyVirtualTourComponent],
      providers: [provideTranslateService()],
    }).compileComponents();

    fixture = TestBed.createComponent(PropertyVirtualTourComponent);
  });

  it('affiche la première vue 360 fournie', () => {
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
    expect(viewerConstructor).toHaveBeenCalledTimes(1);
    expect(viewerConstructor).toHaveBeenCalledWith(
      expect.objectContaining({
        panorama: views[0].url,
      }),
    );
  });

  it('ne crée pas de lecteur lorsqu’aucune vue 360 n’est disponible', () => {
    fixture.componentRef.setInput('views', []);
    fixture.detectChanges();

    expect(viewerConstructor).not.toHaveBeenCalled();
    expect(fixture.nativeElement.querySelector('.virtual-tour__empty')).not.toBeNull();
  });

  it('détruit le lecteur avec le composant', () => {
    fixture.componentRef.setInput('views', [
      {
        libelle: 'Séjour',
        url: '/images/properties/1/360/sejour.jpg',
        ordre: 1,
        texteAlternatif: 'Vue panoramique du séjour',
        surface: 32,
      },
    ]);
    fixture.detectChanges();

    fixture.destroy();

    expect(destroyViewer).toHaveBeenCalledTimes(1);
  });
});

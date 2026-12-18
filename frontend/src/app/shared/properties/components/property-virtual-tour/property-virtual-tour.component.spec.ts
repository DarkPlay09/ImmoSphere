import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';

import { PropertyVirtualTourComponent } from './property-virtual-tour.component';

const { addEventListener, destroyViewer, setPanorama, toggleFullscreen, viewerConstructor } =
  vi.hoisted(() => ({
    addEventListener: vi.fn(),
    destroyViewer: vi.fn(),
    setPanorama: vi.fn(),
    toggleFullscreen: vi.fn(),
    viewerConstructor: vi.fn(),
  }));

const { gyroscopeAddEventListener, gyroscopeIsEnabled, gyroscopeStart, gyroscopeStop } = vi.hoisted(
  () => ({
    gyroscopeAddEventListener: vi.fn(),
    gyroscopeIsEnabled: vi.fn(),
    gyroscopeStart: vi.fn(),
    gyroscopeStop: vi.fn(),
  }),
);

function dispatchOrientation(alpha: number | null): void {
  const event = new Event('deviceorientation') as DeviceOrientationEvent;

  Object.defineProperties(event, {
    alpha: { value: alpha },
    beta: { value: null },
    gamma: { value: null },
    absolute: { value: false },
  });

  window.dispatchEvent(event);
}

vi.mock('@photo-sphere-viewer/gyroscope-plugin', () => ({
  events: {
    GyroscopeUpdatedEvent: {
      type: 'gyroscope-updated',
    },
  },
  GyroscopePlugin: class {
    static withConfig(config: unknown): unknown[] {
      return [this, config];
    }
  },
}));

vi.mock('@photo-sphere-viewer/core', () => ({
  events: {
    FullscreenEvent: {
      type: 'fullscreen',
    },
  },
  Viewer: class {
    constructor(config: unknown) {
      viewerConstructor(config);
    }

    destroy(): void {
      destroyViewer();
    }

    addEventListener(
      type: string,
      listener: (event: { fullscreenEnabled: boolean }) => void,
    ): void {
      addEventListener(type, listener);
    }

    setPanorama(url: string): Promise<boolean> {
      return setPanorama(url);
    }

    toggleFullscreen(): void {
      toggleFullscreen();
    }

    getPlugin(): object {
      return {
        addEventListener: gyroscopeAddEventListener,
        isEnabled: gyroscopeIsEnabled,
        start: gyroscopeStart,
        stop: gyroscopeStop,
      };
    }
  },
}));

describe('PropertyVirtualTourComponent', () => {
  let fixture: ComponentFixture<PropertyVirtualTourComponent>;

  beforeEach(async () => {
    destroyViewer.mockClear();
    addEventListener.mockClear();
    setPanorama.mockReset();
    setPanorama.mockResolvedValue(true);
    toggleFullscreen.mockClear();
    viewerConstructor.mockClear();
    gyroscopeAddEventListener.mockClear();
    gyroscopeIsEnabled.mockReset();
    gyroscopeIsEnabled.mockReturnValue(false);
    gyroscopeStart.mockReset();
    gyroscopeStart.mockResolvedValue(undefined);
    gyroscopeStop.mockClear();

    Object.defineProperty(window, 'DeviceOrientationEvent', {
      configurable: true,
      value: class extends Event {},
    });

    await TestBed.configureTestingModule({
      imports: [PropertyVirtualTourComponent],
      providers: [provideRouter([]), provideTranslateService()],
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
      },
    ] as const;

    fixture.componentRef.setInput('views', views);
    fixture.detectChanges();

    expect(fixture.componentInstance.views()).toBe(views);
    expect(viewerConstructor).toHaveBeenCalledTimes(1);
    expect(viewerConstructor).toHaveBeenCalledWith(
      expect.objectContaining({
        panorama: views[0].url,
        navbar: false,
        canvasBackground: '#f4f0f5',
      }),
    );
  });

  it('ne crée pas de lecteur lorsqu’aucune vue 360 n’est disponible', () => {
    fixture.componentRef.setInput('views', []);
    fixture.detectChanges();

    expect(viewerConstructor).not.toHaveBeenCalled();
    expect(fixture.nativeElement.querySelector('.virtual-tour__empty')).not.toBeNull();
  });

  it('rend le nom des pièces éditable dans la variante éditeur', () => {
    fixture.componentRef.setInput('variant', 'editor');
    fixture.componentRef.setInput('views', [
      {
        libelle: 'Séjour',
        url: '/images/properties/1/360/sejour.jpg',
        ordre: 1,
        texteAlternatif: 'Vue panoramique du séjour',
      },
    ]);
    const renamed = vi.fn();
    fixture.componentInstance.viewRenamed.subscribe(renamed);
    fixture.detectChanges();

    const input = fixture.nativeElement.querySelector(
      '.virtual-tour__room-editor input',
    ) as HTMLInputElement;
    input.value = '  Salon principal  ';
    input.dispatchEvent(new Event('change'));

    expect(renamed).toHaveBeenCalledWith({ ordre: 1, libelle: 'Salon principal' });
  });

  it('détruit le lecteur avec le composant', () => {
    fixture.componentRef.setInput('views', [
      {
        libelle: 'Séjour',
        url: '/images/properties/1/360/sejour.jpg',
        ordre: 1,
        texteAlternatif: 'Vue panoramique du séjour',
      },
    ]);
    fixture.detectChanges();

    fixture.destroy();

    expect(destroyViewer).toHaveBeenCalledTimes(1);
  });

  it('change le panorama depuis la barre des pièces', async () => {
    const views = [
      {
        libelle: 'Séjour',
        url: '/images/properties/1/360/sejour.jpg',
        ordre: 1,
        texteAlternatif: 'Vue panoramique du séjour',
      },
      {
        libelle: 'Cuisine',
        url: '/images/properties/1/360/cuisine.jpg',
        ordre: 2,
        texteAlternatif: 'Vue panoramique de la cuisine',
      },
    ];

    fixture.componentRef.setInput('views', views);
    fixture.detectChanges();

    const roomButtons = fixture.nativeElement.querySelectorAll('.virtual-tour__rooms button');
    roomButtons[1].click();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(setPanorama).toHaveBeenCalledWith(views[1].url);
    expect(fixture.componentInstance.selectedView()).toBe(views[1]);
  });

  it('met immédiatement à jour la pièce pendant le chargement du panorama', async () => {
    const views = [
      {
        libelle: 'Séjour',
        url: '/images/properties/1/360/sejour.jpg',
        ordre: 1,
        texteAlternatif: 'Vue panoramique du séjour',
      },
      {
        libelle: 'Cuisine',
        url: '/images/properties/1/360/cuisine.jpg',
        ordre: 2,
        texteAlternatif: 'Vue panoramique de la cuisine',
      },
    ];
    let finishLoading!: (changed: boolean) => void;

    setPanorama.mockReturnValueOnce(
      new Promise<boolean>((resolve) => {
        finishLoading = resolve;
      }),
    );
    fixture.componentRef.setInput('views', views);
    fixture.detectChanges();

    const roomButtons = fixture.nativeElement.querySelectorAll('.virtual-tour__rooms button');
    roomButtons[1].click();
    fixture.detectChanges();

    expect(fixture.componentInstance.selectedView()).toBe(views[1]);
    expect(fixture.componentInstance.isChangingView()).toBe(true);
    expect(fixture.nativeElement.querySelector('.virtual-tour__loading')).not.toBeNull();

    finishLoading(true);
    await fixture.whenStable();
  });

  it('revient à la pièce précédente si le panorama ne charge pas', async () => {
    const views = [
      {
        libelle: 'Séjour',
        url: '/images/properties/1/360/sejour.jpg',
        ordre: 1,
        texteAlternatif: 'Vue panoramique du séjour',
      },
      {
        libelle: 'Cuisine',
        url: '/images/properties/1/360/cuisine.jpg',
        ordre: 2,
        texteAlternatif: 'Vue panoramique de la cuisine',
      },
    ];

    setPanorama.mockResolvedValueOnce(false);
    fixture.componentRef.setInput('views', views);
    fixture.detectChanges();

    const roomButtons = fixture.nativeElement.querySelectorAll('.virtual-tour__rooms button');
    roomButtons[1].click();
    await fixture.whenStable();

    expect(fixture.componentInstance.selectedView()).toBe(views[0]);
    expect(fixture.componentInstance.isChangingView()).toBe(false);
  });

  it('affiche la navigation entre les vues uniquement en plein écran', async () => {
    const views = [
      {
        libelle: 'Séjour',
        url: '/images/properties/1/360/sejour.jpg',
        ordre: 1,
        texteAlternatif: 'Vue panoramique du séjour',
      },
      {
        libelle: 'Cuisine',
        url: '/images/properties/1/360/cuisine.jpg',
        ordre: 2,
        texteAlternatif: 'Vue panoramique de la cuisine',
      },
    ];

    fixture.componentRef.setInput('views', views);
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('.virtual-tour__arrow')).toBeNull();

    const fullscreenListener = addEventListener.mock.calls[0][1] as (event: {
      fullscreenEnabled: boolean;
    }) => void;
    fullscreenListener({ fullscreenEnabled: true });
    fixture.detectChanges();

    const nextButton: HTMLButtonElement = fixture.nativeElement.querySelector(
      '.virtual-tour__arrow--next',
    );
    nextButton.click();
    await fixture.whenStable();

    expect(setPanorama).toHaveBeenCalledWith(views[1].url);
  });

  it('utilise le bouton plein écran personnalisé', () => {
    fixture.componentRef.setInput('views', [
      {
        libelle: 'Séjour',
        url: '/images/properties/1/360/sejour.jpg',
        ordre: 1,
        texteAlternatif: 'Vue panoramique du séjour',
      },
    ]);
    fixture.detectChanges();

    const fullscreenButton: HTMLButtonElement = fixture.nativeElement.querySelector(
      '.virtual-tour__fullscreen',
    );
    fullscreenButton.click();

    expect(toggleFullscreen).toHaveBeenCalledTimes(1);
  });

  it('active le gyroscope uniquement après une action utilisateur', async () => {
    fixture.componentRef.setInput('views', [
      {
        libelle: 'Séjour',
        url: '/images/properties/1/360/sejour.jpg',
        ordre: 1,
        texteAlternatif: 'Vue panoramique du séjour',
      },
    ]);
    fixture.detectChanges();
    dispatchOrientation(0);
    await fixture.whenStable();
    fixture.detectChanges();

    expect(gyroscopeStart).not.toHaveBeenCalled();

    const gyroscopeButton: HTMLButtonElement = fixture.nativeElement.querySelector(
      '.virtual-tour__gyroscope',
    );
    gyroscopeButton.click();
    await Promise.resolve();
    dispatchOrientation(0);
    await fixture.whenStable();

    expect(gyroscopeStart).toHaveBeenCalledWith('smooth');
    expect(fixture.componentInstance.gyroscopeSupport()).toBe('supported');
  });

  it('affiche un message lorsque la permission du gyroscope est refusée', async () => {
    gyroscopeStart.mockRejectedValueOnce(new Error('permission refusée'));
    fixture.componentRef.setInput('views', [
      {
        libelle: 'Séjour',
        url: '/images/properties/1/360/sejour.jpg',
        ordre: 1,
        texteAlternatif: 'Vue panoramique du séjour',
      },
    ]);
    fixture.detectChanges();
    dispatchOrientation(0);
    await fixture.whenStable();
    fixture.detectChanges();

    const gyroscopeButton: HTMLButtonElement = fixture.nativeElement.querySelector(
      '.virtual-tour__gyroscope',
    );
    gyroscopeButton.click();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(fixture.componentInstance.gyroscopePermissionDenied()).toBe(true);
    expect(fixture.nativeElement.querySelector('.virtual-tour__gyroscope-error')).not.toBeNull();
  });

  it('grise le gyroscope et explique son indisponibilité lorsque les données sont nulles', async () => {
    vi.useFakeTimers();

    try {
      fixture.componentRef.setInput('views', [
        {
          libelle: 'Séjour',
          url: '/images/properties/1/360/sejour.jpg',
          ordre: 1,
          texteAlternatif: 'Vue panoramique du séjour',
        },
      ]);
      fixture.detectChanges();
      dispatchOrientation(null);

      await vi.advanceTimersByTimeAsync(3000);
      fixture.detectChanges();

      expect(fixture.componentInstance.gyroscopeSupport()).toBe('unsupported');
      const gyroscopeButton: HTMLButtonElement = fixture.nativeElement.querySelector(
        '.virtual-tour__gyroscope',
      );

      expect(gyroscopeButton).not.toBeNull();
      expect(gyroscopeButton.classList).toContain('virtual-tour__gyroscope--unavailable');

      gyroscopeButton.click();
      fixture.detectChanges();

      expect(fixture.componentInstance.gyroscopeDataUnavailable()).toBe(true);
      expect(fixture.nativeElement.querySelector('.virtual-tour__gyroscope-error')).not.toBeNull();

      await vi.advanceTimersByTimeAsync(3300);
      fixture.detectChanges();

      expect(fixture.componentInstance.gyroscopeDataUnavailable()).toBe(false);
      expect(fixture.nativeElement.querySelector('.virtual-tour__gyroscope-error')).toBeNull();
    } finally {
      vi.useRealTimers();
    }
  });
});

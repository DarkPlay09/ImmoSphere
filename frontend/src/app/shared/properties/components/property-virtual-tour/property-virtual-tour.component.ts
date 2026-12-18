import {
  AfterViewInit,
  ChangeDetectionStrategy,
  Component,
  computed,
  ElementRef,
  inject,
  OnDestroy,
  TemplateRef,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { NgTemplateOutlet, ViewportScroller } from '@angular/common';
import { Router } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { events, Viewer } from '@photo-sphere-viewer/core';
import { events as gyroscopeEvents, GyroscopePlugin } from '@photo-sphere-viewer/gyroscope-plugin';

import type { Property360View } from '../../models/property-360-view.model';

@Component({
  selector: 'app-property-virtual-tour',
  imports: [NgTemplateOutlet, TranslatePipe],
  templateUrl: './property-virtual-tour.component.html',
  styleUrl: './property-virtual-tour.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PropertyVirtualTourComponent implements AfterViewInit, OnDestroy {
  private static readonly orientationDetectionTimeoutMs = 3000;
  private static readonly gyroscopeMessageDurationMs = 3300;

  private readonly router = inject(Router);
  private readonly viewportScroller = inject(ViewportScroller);

  readonly views = input.required<readonly Property360View[]>();
  readonly variant = input<'detail' | 'showcase' | 'editor'>('detail');
  readonly propertyId = input<number | null>(null);
  readonly showcaseTitle = input('');
  readonly showcaseSummary = input<TemplateRef<unknown> | null>(null);
  readonly savingViewOrders = input<ReadonlySet<number>>(new Set<number>());
  readonly viewRenamed = output<{ ordre: number; libelle: string }>();
  readonly orderedViews = computed(() => [...this.views()].sort((a, b) => a.ordre - b.ordre));
  readonly selectedViewIndex = signal(0);
  readonly selectedView = computed(() => this.orderedViews()[this.selectedViewIndex()]);
  readonly isFullscreen = signal(false);
  readonly isChangingView = signal(false);
  readonly gyroscopeSupport = signal<
    'checking' | 'permission-required' | 'supported' | 'unsupported'
  >('checking');
  readonly isGyroscopeEnabled = signal(false);
  readonly isGyroscopeRequesting = signal(false);
  readonly gyroscopePermissionDenied = signal(false);
  readonly gyroscopeDataUnavailable = signal(false);

  private readonly viewerContainer = viewChild<ElementRef<HTMLDivElement>>('viewerContainer');
  private viewer?: Viewer;
  private gyroscopePlugin?: GyroscopePlugin;
  private cancelOrientationDetection?: () => void;
  private gyroscopeMessageTimeoutId?: number;
  private isDestroyed = false;

  ngAfterViewInit(): void {
    const container = this.viewerContainer()?.nativeElement;
    const firstView = this.orderedViews()[0];

    if (!container || !firstView) {
      return;
    }

    this.viewer = new Viewer({
      container,
      panorama: firstView.url,
      navbar: false,
      canvasBackground: '#f4f0f5',
      plugins: [
        GyroscopePlugin.withConfig({
          touchmove: true,
          roll: false,
          absolutePosition: false,
          moveMode: 'smooth',
        }),
      ],
    });

    this.gyroscopePlugin = this.viewer.getPlugin<GyroscopePlugin>(GyroscopePlugin);
    this.detectGyroscopeSupport();

    this.gyroscopePlugin.addEventListener(gyroscopeEvents.GyroscopeUpdatedEvent.type, (event) => {
      this.isGyroscopeEnabled.set(event.gyroscopeEnabled);
    });

    this.viewer.addEventListener(events.FullscreenEvent.type, (event) => {
      this.isFullscreen.set(event.fullscreenEnabled);
    });
  }

  async selectView(index: number): Promise<void> {
    const view = this.orderedViews()[index];

    if (!this.viewer || !view || index === this.selectedViewIndex() || this.isChangingView()) {
      return;
    }

    const previousIndex = this.selectedViewIndex();

    this.selectedViewIndex.set(index);
    this.isChangingView.set(true);

    try {
      const panoramaChanged = await this.viewer.setPanorama(view.url);

      if (!panoramaChanged) {
        this.selectedViewIndex.set(previousIndex);
      }
    } catch (error) {
      console.error('Impossible de charger la vue 360° sélectionnée :', error);
      this.selectedViewIndex.set(previousIndex);
    } finally {
      this.isChangingView.set(false);
    }
  }

  showPreviousView(): void {
    const viewCount = this.orderedViews().length;

    if (viewCount > 1) {
      void this.selectView((this.selectedViewIndex() - 1 + viewCount) % viewCount);
    }
  }

  showNextView(): void {
    const viewCount = this.orderedViews().length;

    if (viewCount > 1) {
      void this.selectView((this.selectedViewIndex() + 1) % viewCount);
    }
  }

  renameView(view: Property360View, inputElement: HTMLInputElement): void {
    const libelle = inputElement.value.trim();
    inputElement.value = libelle || view.libelle;
    if (!libelle || libelle === view.libelle) return;

    this.viewRenamed.emit({ ordre: view.ordre, libelle });
  }

  toggleFullscreen(): void {
    this.viewer?.toggleFullscreen();
  }

  async toggleGyroscope(): Promise<void> {
    if (!this.gyroscopePlugin || this.isGyroscopeRequesting()) {
      return;
    }

    this.hideGyroscopeMessage();

    if (this.gyroscopeSupport() === 'unsupported') {
      this.showGyroscopeMessage('data-unavailable');
      return;
    }

    if (this.gyroscopePlugin.isEnabled()) {
      this.gyroscopePlugin.stop();
      return;
    }

    this.isGyroscopeRequesting.set(true);

    try {
      await this.gyroscopePlugin.start('smooth');

      const receivesOrientationData = await this.waitForUsableOrientationData();

      if (!receivesOrientationData) {
        this.gyroscopePlugin.stop();
        this.gyroscopeSupport.set('unsupported');
        this.showGyroscopeMessage('data-unavailable');
        return;
      }

      this.gyroscopeSupport.set('supported');
    } catch {
      this.showGyroscopeMessage('permission-denied');
    } finally {
      this.isGyroscopeRequesting.set(false);
    }
  }

  private detectGyroscopeSupport(): void {
    if (!this.hasOrientationApi()) {
      this.gyroscopeSupport.set('unsupported');
      return;
    }

    if (this.requiresOrientationPermission()) {
      // Sur iOS, les données restent bloquées jusqu'au clic qui demande la permission.
      this.gyroscopeSupport.set('permission-required');
      return;
    }

    void this.waitForUsableOrientationData().then((supported) => {
      if (!this.isDestroyed) {
        this.gyroscopeSupport.set(supported ? 'supported' : 'unsupported');
      }
    });
  }

  private hasOrientationApi(): boolean {
    return 'DeviceOrientationEvent' in window;
  }

  private requiresOrientationPermission(): boolean {
    const orientationEvent = window.DeviceOrientationEvent as typeof DeviceOrientationEvent & {
      requestPermission?: () => Promise<'granted' | 'denied'>;
    };

    return typeof orientationEvent.requestPermission === 'function';
  }

  private waitForUsableOrientationData(): Promise<boolean> {
    this.cancelPendingOrientationDetection();

    return new Promise((resolve) => {
      let timeoutId: number | undefined;
      let completed = false;

      const finishDetection = (supported: boolean): void => {
        if (completed) {
          return;
        }

        completed = true;
        window.removeEventListener('deviceorientation', handleOrientation);

        if (timeoutId !== undefined) {
          window.clearTimeout(timeoutId);
        }

        this.cancelOrientationDetection = undefined;
        resolve(supported);
      };

      const handleOrientation = (event: DeviceOrientationEvent): void => {
        if (this.hasUsableOrientationData(event)) {
          finishDetection(true);
        }
      };

      window.addEventListener('deviceorientation', handleOrientation);
      timeoutId = window.setTimeout(
        () => finishDetection(false),
        PropertyVirtualTourComponent.orientationDetectionTimeoutMs,
      );
      this.cancelOrientationDetection = () => finishDetection(false);
    });
  }

  private hasUsableOrientationData(event: DeviceOrientationEvent): boolean {
    return [event.alpha, event.beta, event.gamma].some(
      (value) => typeof value === 'number' && Number.isFinite(value),
    );
  }

  private cancelPendingOrientationDetection(): void {
    this.cancelOrientationDetection?.();
    this.cancelOrientationDetection = undefined;
  }

  private showGyroscopeMessage(type: 'permission-denied' | 'data-unavailable'): void {
    this.hideGyroscopeMessage();
    this.gyroscopePermissionDenied.set(type === 'permission-denied');
    this.gyroscopeDataUnavailable.set(type === 'data-unavailable');

    this.gyroscopeMessageTimeoutId = window.setTimeout(() => {
      this.gyroscopePermissionDenied.set(false);
      this.gyroscopeDataUnavailable.set(false);
      this.gyroscopeMessageTimeoutId = undefined;
    }, PropertyVirtualTourComponent.gyroscopeMessageDurationMs);
  }

  private hideGyroscopeMessage(): void {
    if (this.gyroscopeMessageTimeoutId !== undefined) {
      window.clearTimeout(this.gyroscopeMessageTimeoutId);
      this.gyroscopeMessageTimeoutId = undefined;
    }

    this.gyroscopePermissionDenied.set(false);
    this.gyroscopeDataUnavailable.set(false);
  }

  async openPropertyDetails(propertyId: number): Promise<void> {
    const navigationSucceeded = await this.router.navigate(['/properties', propertyId]);

    if (navigationSucceeded) {
      requestAnimationFrame(() => {
        this.viewportScroller.scrollToPosition([0, 0]);
      });
    }
  }

  ngOnDestroy(): void {
    this.isDestroyed = true;
    this.cancelPendingOrientationDetection();
    this.hideGyroscopeMessage();
    this.viewer?.destroy();
  }
}

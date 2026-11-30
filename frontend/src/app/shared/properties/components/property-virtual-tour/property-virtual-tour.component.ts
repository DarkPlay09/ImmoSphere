import {
  AfterViewInit,
  ChangeDetectionStrategy,
  Component,
  computed,
  ElementRef,
  inject,
  OnDestroy,
  input,
  signal,
  viewChild,
} from '@angular/core';
import { ViewportScroller } from '@angular/common';
import { Router } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { events, Viewer } from '@photo-sphere-viewer/core';
import {
  events as gyroscopeEvents,
  GyroscopePlugin,
} from '@photo-sphere-viewer/gyroscope-plugin';

import type { Property360View } from '../../models/property-360-view.model';

@Component({
  selector: 'app-property-virtual-tour',
  imports: [TranslatePipe],
  templateUrl: './property-virtual-tour.component.html',
  styleUrl: './property-virtual-tour.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PropertyVirtualTourComponent implements AfterViewInit, OnDestroy {
  private readonly router = inject(Router);
  private readonly viewportScroller = inject(ViewportScroller);

  readonly views = input.required<readonly Property360View[]>();
  readonly variant = input<'detail' | 'showcase'>('detail');
  readonly propertyId = input<number | null>(null);
  readonly orderedViews = computed(() => [...this.views()].sort((a, b) => a.ordre - b.ordre));
  readonly selectedViewIndex = signal(0);
  readonly selectedView = computed(() => this.orderedViews()[this.selectedViewIndex()]);
  readonly isFullscreen = signal(false);
  readonly isChangingView = signal(false);
  readonly gyroscopeSupport = signal<'checking' | 'supported' | 'unsupported'>('checking');
  readonly isGyroscopeEnabled = signal(false);
  readonly isGyroscopeRequesting = signal(false);
  readonly gyroscopePermissionDenied = signal(false);

  private readonly viewerContainer = viewChild<ElementRef<HTMLDivElement>>('viewerContainer');
  private viewer?: Viewer;
  private gyroscopePlugin?: GyroscopePlugin;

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

    void this.gyroscopePlugin
      .isSupported()
      .then((supported) => {
        this.gyroscopeSupport.set(supported ? 'supported' : 'unsupported');
      })
      .catch(() => {
        this.gyroscopeSupport.set('unsupported');
      });

    this.gyroscopePlugin.addEventListener(
      gyroscopeEvents.GyroscopeUpdatedEvent.type,
      (event) => {
        this.isGyroscopeEnabled.set(event.gyroscopeEnabled);
      },
    );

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

  toggleFullscreen(): void {
    this.viewer?.toggleFullscreen();
  }

  async toggleGyroscope(): Promise<void> {
    if (!this.gyroscopePlugin || this.isGyroscopeRequesting()) {
      return;
    }

    this.gyroscopePermissionDenied.set(false);

    if (this.gyroscopePlugin.isEnabled()) {
      this.gyroscopePlugin.stop();
      return;
    }

    this.isGyroscopeRequesting.set(true);

    try {
      await this.gyroscopePlugin.start('smooth');
    } catch {
      this.gyroscopePermissionDenied.set(true);
    } finally {
      this.isGyroscopeRequesting.set(false);
    }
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
    this.viewer?.destroy();
  }
}

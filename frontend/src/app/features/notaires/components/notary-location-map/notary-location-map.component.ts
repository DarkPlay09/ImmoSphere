import { isPlatformBrowser } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  effect,
  inject,
  input,
  PLATFORM_ID,
  viewChild,
} from '@angular/core';

import * as L from 'leaflet';

@Component({
  selector: 'app-notary-location-map',
  standalone: true,
  templateUrl: './notary-location-map.component.html',
  styleUrl: './notary-location-map.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotaryLocationMapComponent {
  private readonly platformId = inject(PLATFORM_ID);

  private readonly mapElement = viewChild<ElementRef<HTMLDivElement>>('mapElement');

  readonly latitude = input.required<number>();

  readonly longitude = input.required<number>();

  readonly ariaLabel = input.required<string>();

  constructor() {
    effect((onCleanup) => {
      const element = this.mapElement()?.nativeElement;
      const latitude = this.latitude();
      const longitude = this.longitude();

      if (
        !element ||
        !isPlatformBrowser(this.platformId) ||
        !Number.isFinite(latitude) ||
        !Number.isFinite(longitude) ||
        Math.abs(latitude) > 90 ||
        Math.abs(longitude) > 180
      ) {
        return;
      }

      const map = L.map(element, {
        scrollWheelZoom: false,
      }).setView([latitude, longitude], 15);

      L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
        maxZoom: 19,
        attribution: '&copy; OpenStreetMap contributors',
      }).addTo(map);

      L.circleMarker([latitude, longitude], {
        radius: 9,
        color: '#ffffff',
        weight: 3,
        fillColor: '#521453',
        fillOpacity: 1,
      }).addTo(map);

      const observer = new ResizeObserver(() => {
        map.invalidateSize();
      });

      observer.observe(element);

      onCleanup(() => {
        observer.disconnect();
        map.remove();
      });
    });
  }
}

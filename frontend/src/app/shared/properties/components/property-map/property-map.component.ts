import { isPlatformBrowser } from '@angular/common';
import {
  AfterViewInit,
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  OnChanges,
  OnDestroy,
  PLATFORM_ID,
  SimpleChanges,
  ViewChild,
  ViewEncapsulation,
  inject,
  input,
  output,
} from '@angular/core';

import * as L from 'leaflet';
import { PropertyMapItem } from '../../../notaries/models/property-map-tiem.model';
import { groupConfidentialMapProperties } from '../../mappers/property-map.mapper';
import type { PropertySearchArea } from '../../utils/property-radius-search';

import { TranslateService } from '@ngx-translate/core';

import { takeUntilDestroyed } from '@angular/core/rxjs-interop';

@Component({
  selector: 'app-property-map',
  standalone: true,
  templateUrl: './property-map.component.html',
  styleUrl: './property-map.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  encapsulation: ViewEncapsulation.None,
})
export class PropertyMapComponent implements AfterViewInit, OnChanges, OnDestroy {
  @ViewChild('mapElement')
  private mapElement!: ElementRef<HTMLDivElement>;

  readonly properties = input.required<readonly PropertyMapItem[]>();
  readonly selectedPropertyId = input<number | null>(null);
  readonly searchArea = input<PropertySearchArea | null>(null);
  readonly groupConfidentialProperties = input(false);
  readonly maxMarkerZoom = input(11);
  readonly ariaLabel = input('Carte interactive des biens immobiliers');

  readonly propertySelected = output<number>();

  private readonly platformId = inject(PLATFORM_ID);

  private readonly translate = inject(TranslateService);

  private map?: L.Map;
  private markerLayer?: L.LayerGroup;
  private radiusLayer?: L.Circle;
  private readonly markers = new Map<L.Marker, readonly PropertyMapItem[]>();

  constructor() {
    this.translate.onLangChange.pipe(takeUntilDestroyed()).subscribe(() => {
      this.updateSelectedMarker();
    });
  }

  ngAfterViewInit(): void {
    if (!isPlatformBrowser(this.platformId)) return;

    this.map = L.map(this.mapElement.nativeElement, {
      zoomControl: false,
      scrollWheelZoom: false,
      attributionControl: false,
    }).setView([50.8503, 4.3517], 10);

    L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
      maxZoom: 19,
      attribution: '&copy; OpenStreetMap contributors',
    }).addTo(this.map);

    L.control
      .zoom({
        position: 'topright',
      })
      .addTo(this.map);

    L.control
      .attribution({
        position: 'bottomleft',
      })
      .addTo(this.map);

    this.markerLayer = L.layerGroup().addTo(this.map);

    this.renderMarkers();
  }

  ngOnChanges(changes: SimpleChanges): void {
    if (!this.map) return;

    if (changes['properties'] || changes['searchArea'] || changes['groupConfidentialProperties'] || changes['maxMarkerZoom']) {
      this.renderMarkers();
    } else if (changes['selectedPropertyId']) {
      this.updateSelectedMarker();
    }
  }

  // ==========================================
  // CRÉATION DES MARQUEURS
  // ==========================================

  private createPriceIcon(
    property: PropertyMapItem,

    selected: boolean,
    count: number,
  ): L.DivIcon {
    const precision = property.locationPrecision ?? 'approximate';

    const price =
      property.price >= 10000
        ? `${Math.round(property.price / 1000)}k€`
        : `${property.price.toLocaleString('fr-BE')} €`;

    const element = document.createElement('span');

    element.classList.add(
      'property-map__price-marker',

      `property-map__price-marker--${precision}`,
    );

    if (selected) {
      element.classList.add('property-map__price-marker--selected');
    }

    if (precision !== 'exact') {
      const icon = document.createElement('span');

      icon.classList.add('property-map__precision-icon');

      icon.setAttribute('aria-hidden', 'true');

      if (precision === 'confidential') {
        icon.classList.add('material-symbols-outlined');

        icon.textContent = 'lock';
      } else {
        icon.textContent = '≈';
      }

      element.appendChild(icon);
    }

    const priceElement = document.createElement('span');

    priceElement.textContent = count > 1 ? this.groupLabel(count) : price;

    element.appendChild(priceElement);

    return L.divIcon({
      className: 'property-map__marker-wrapper',

      html: element,

      iconSize: [84, 28],

      iconAnchor: [42, 14],
    });
  }

  private renderMarkers(): void {
    if (!this.map || !this.markerLayer) return;

    this.markerLayer.clearLayers();
    this.markers.clear();

    const properties = this.properties();
    const groups = this.groupConfidentialProperties()
      ? groupConfidentialMapProperties(properties)
      : properties.map((property) => [property]);

    for (const group of groups) {
      const property = group[0];
      const selected = group.some(({ id }) => id === this.selectedPropertyId());
      const marker = L.marker([property.latitude, property.longitude], {
        icon: this.createPriceIcon(property, selected, group.length),
        keyboard: true,
        title: this.markerTitle(property, group.length),
      });

      if (group.length > 1) {
        marker.bindPopup(() => this.createGroupPopup(group, marker), { maxHeight: 240 });
      } else {
        marker.on('click', () => this.propertySelected.emit(property.id));
      }

      marker.addTo(this.markerLayer);
      this.markers.set(marker, group);
    }

    const searchBounds = this.renderSearchArea();

    if (searchBounds) {
      this.map.fitBounds(searchBounds, {
        padding: [24, 24],
        maxZoom: 13,
        animate: false,
      });
    } else if (properties.length > 0) {
      const bounds = L.latLngBounds(
        properties.map((property) => [property.latitude, property.longitude]),
      );

      this.map.fitBounds(bounds, {
        padding: [65, 65],
        maxZoom: this.maxMarkerZoom(),
        animate: false,
      });
    }

    this.updateSelectedMarker();
  }

  private createGroupPopup(properties: readonly PropertyMapItem[], marker: L.Marker): HTMLElement {
    const popup = document.createElement('div');
    popup.className = 'property-map__group-popup';

    const heading = document.createElement('strong');
    heading.textContent = `${properties[0].city} · ${this.groupLabel(properties.length)}`;
    const list = document.createElement('ul');

    for (const property of properties) {
      const row = document.createElement('li');
      const button = document.createElement('button');
      button.type = 'button';

      const image = document.createElement('img');
      image.src = property.imageUrl;
      image.alt = '';

      const details = document.createElement('span');
      const title = document.createElement('span');
      title.textContent = property.title || property.city;
      const price = document.createElement('strong');
      price.textContent = `${property.price.toLocaleString('fr-BE')} €`;

      details.append(title, price);
      button.append(image, details);
      button.addEventListener('click', () => {
        this.propertySelected.emit(property.id);
        marker.closePopup();
        marker.getElement()?.focus();
      });

      row.append(button);
      list.append(row);
    }

    popup.append(heading, list);
    return popup;
  }

  // ==========================================
  // ZONE DE RECHERCHE
  // ==========================================

  private renderSearchArea(): L.LatLngBounds | null {
    this.radiusLayer?.remove();
    this.radiusLayer = undefined;

    const area = this.searchArea();

    if (!this.map || !area) {
      return null;
    }

    this.radiusLayer = L.circle([area.center.latitude, area.center.longitude], {
      radius: area.radiusKm * 1000,
      color: '#521453',
      weight: 2,
      opacity: 0.85,
      fillColor: '#521453',
      fillOpacity: 0.10,
      dashArray: '6 4',
      interactive: false,
    }).addTo(this.map);

    return this.radiusLayer.getBounds();
  }

  // ==========================================
  // ACTUALISATION DES MARQUEURS
  // ==========================================

  private updateSelectedMarker(): void {
    if (!this.map) {
      return;
    }

    const selectedId = this.selectedPropertyId();

    for (const [marker, group] of this.markers) {
      const property = group[0];
      const selected = group.some(({ id }) => id === selectedId);

      const title = this.markerTitle(property, group.length);

      marker.options.title = title;

      marker.setIcon(
        this.createPriceIcon(
          property,

          selected,
          group.length,
        ),
      );

      marker.setZIndexOffset(selected ? 1000 : 0);

      const element = marker.getElement();

      element?.setAttribute('title', title);

      element?.setAttribute('aria-label', title);
    }
  }

  focus(): void {
    const element = this.map?.getContainer();
    if (!element) return;

    element.scrollIntoView({
      behavior: 'smooth',
      block: 'center',
    });

    element.focus();
  }

  ngOnDestroy(): void {
    this.radiusLayer?.remove();
    this.radiusLayer = undefined;
    this.map?.remove();
    this.markers.clear();
  }

  // ==========================================
  // ACCESSIBILITÉ DES MARQUEURS
  // ==========================================

  private markerTitle(property: PropertyMapItem, count: number): string {
    const precision = property.locationPrecision ?? 'approximate';

    const label = this.translate.instant(`propertyMap.${precision}`);

    const value = count > 1 ? this.groupLabel(count) : `${property.price.toLocaleString('fr-BE')} €`;

    return `${property.city} — ${value} — ${label}`;
  }

  private groupLabel(count: number): string {
    return this.translate.instant('propertyMap.propertyCount', { count });
  }
}

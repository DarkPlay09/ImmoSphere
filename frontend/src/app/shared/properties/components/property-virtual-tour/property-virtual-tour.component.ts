import {
  AfterViewInit,
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  OnDestroy,
  input,
  viewChild,
} from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { Viewer } from '@photo-sphere-viewer/core';

import type { Property360View } from '../../models/property-360-view.model';

@Component({
  selector: 'app-property-virtual-tour',
  imports: [TranslatePipe],
  templateUrl: './property-virtual-tour.component.html',
  styleUrl: './property-virtual-tour.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PropertyVirtualTourComponent implements AfterViewInit, OnDestroy {
  readonly views = input.required<readonly Property360View[]>();

  private readonly viewerContainer = viewChild<ElementRef<HTMLDivElement>>('viewerContainer');
  private viewer?: Viewer;

  ngAfterViewInit(): void {
    const container = this.viewerContainer()?.nativeElement;
    const firstView = this.views()[0];

    if (!container || !firstView) {
      return;
    }

    this.viewer = new Viewer({
      container,
      panorama: firstView.url,
    });
  }

  ngOnDestroy(): void {
    this.viewer?.destroy();
  }
}

import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { Router } from '@angular/router';
import { ImageBienResponseDto } from '../../data-access/property-detail-response.model';
import { PropertyImageLightboxComponent } from '../property-image-lightbox/property-image-lightbox.component';
import { PropertyFavoriteButtonComponent } from '../../../../shared/properties/components/property-favorite-button/property-favorite-button.component';

@Component({
  selector: 'app-property-gallery',
  imports: [TranslatePipe, PropertyImageLightboxComponent, PropertyFavoriteButtonComponent],
  templateUrl: './property-gallery.component.html',
  styleUrl: './property-gallery.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PropertyGalleryComponent {
  private readonly router = inject(Router);

  readonly propertyId = input.required<number>();
  readonly images = input.required<readonly ImageBienResponseDto[]>();
  readonly selectedImageIndex = signal<number | null>(null);

  readonly orderedImages = computed(() =>
    [...this.images()].sort((first, second) => first.ordre - second.ordre),
  );

  readonly displayedImages = computed(() => this.orderedImages().slice(0, 5));

  onLoginRequested(): void {
    void this.router.navigate(['/login']);
  }

  openImage(index: number): void {
    this.selectedImageIndex.set(index);
  }

  closeLightbox(): void {
    this.selectedImageIndex.set(null);
  }

  async share(): Promise<void> {
    if (navigator.share) {
      await navigator.share({ url: window.location.href });
      return;
    }

    await navigator.clipboard.writeText(window.location.href);
  }
}

import { ChangeDetectionStrategy, Component, ElementRef, computed, input, output, viewChild } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

import { resolveApiImageUrl } from '../../../../shared/properties/mappers/property-search.mapper';
import { AvatarComponent } from '../../../../shared/ui/avatar/avatar.component';
import { getMonogram } from '../../../../shared/utils/profile-initials';
import { AgencyFormSectionComponent } from '../agency-form-section/agency-form-section.component';

/** Formats acceptés par l'API (le SVG est refusé : il peut contenir du script). */
export const AGENCY_LOGO_ACCEPT = 'image/png,image/jpeg,image/webp';

/** Section 04 : aperçu du logo (ou initiales), « Remplacer » et suppression. L'envoi est fait par la page. */
@Component({
  selector: 'app-agency-logo-section',
  standalone: true,
  imports: [TranslatePipe, AvatarComponent, AgencyFormSectionComponent],
  templateUrl: './agency-logo-section.component.html',
  styleUrl: './agency-logo-section.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyLogoSectionComponent {
  readonly agencyName = input.required<string>();
  readonly logoUrl = input<string | null>(null);
  readonly busy = input(false);
  readonly errorKey = input<string | null>(null);

  readonly replaceRequested = output<File>();
  readonly removeRequested = output<void>();

  private readonly fileInput = viewChild.required<ElementRef<HTMLInputElement>>('fileInput');

  readonly accept = AGENCY_LOGO_ACCEPT;
  readonly logoSrc = computed(() => resolveApiImageUrl(this.logoUrl()));
  /** Monogramme affiché sans logo : « Immo Meuse (démo) » donne « IM ». */
  readonly monogram = computed(() => getMonogram(this.agencyName()));

  chooseFile(): void {
    this.fileInput().nativeElement.click();
  }

  onFileSelected(input: HTMLInputElement): void {
    const file = input.files?.[0];
    if (file) {
      this.replaceRequested.emit(file);
    }
    input.value = '';
  }
}

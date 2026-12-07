import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';

import { ModalComponent } from '../../../../shared/ui/modal/modal.component';

import type { NotaryAssociationReceipt } from '../../models/notary-association.model';

@Component({
  selector: 'app-notary-association-success-modal',
  standalone: true,
  imports: [RouterLink, TranslatePipe, ModalComponent],
  templateUrl: './notary-association-success-modal.component.html',
  styleUrl: './notary-association-success-modal.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotaryAssociationSuccessModalComponent {
  private readonly translate = inject(TranslateService);

  readonly receipt = input.required<NotaryAssociationReceipt>();

  readonly changeMode = input(false);

  readonly fileRoute = input<string[] | null>(null);

  readonly emailNotificationsEnabled = input(false);

  readonly closeRequested = output<void>();

  readonly notaryLabel = computed(() => {
    const receipt = this.receipt();

    return receipt.officeName
      ? `${receipt.notaryName} (${receipt.officeName})`
      : receipt.notaryName;
  });

  readonly fileLabel = computed(() => {
    const receipt = this.receipt();

    return receipt.fileLocation
      ? `${receipt.fileTitle} (${receipt.fileLocation})`
      : receipt.fileTitle;
  });

  readonly submittedDate = computed(() => {
    const value = new Date(this.receipt().submittedAtUtc);

    if (Number.isNaN(value.getTime())) {
      return null;
    }

    const language = this.translate.currentLang() ?? 'fr';

    const locales: Record<string, string> = {
      fr: 'fr-BE',
      en: 'en-GB',
      nl: 'nl-BE',
      de: 'de-BE',
    };

    return new Intl.DateTimeFormat(locales[language] ?? 'fr-BE', {
      dateStyle: 'long',
      timeZone: 'Europe/Brussels',
    }).format(value);
  });

  readonly submittedToday = computed(() => {
    const value = new Date(this.receipt().submittedAtUtc);

    if (Number.isNaN(value.getTime())) {
      return false;
    }

    const formatter = new Intl.DateTimeFormat('fr-BE', {
      year: 'numeric',
      month: '2-digit',
      day: '2-digit',
      timeZone: 'Europe/Brussels',
    });

    return formatter.format(value) === formatter.format(new Date());
  });

  close(): void {
    this.closeRequested.emit();
  }
}

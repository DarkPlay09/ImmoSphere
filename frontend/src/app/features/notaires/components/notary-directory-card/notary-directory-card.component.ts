import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { TranslatePipe } from '@ngx-translate/core';

import { AvatarComponent } from '../../../../shared/ui/avatar/avatar.component';
import { ActionButtonComponent } from '../../../../shared/ui/action-button/action-button.component';

import type { NotaryDirectoryEntry } from '../../models/notary-directory.model';

@Component({
  selector: 'app-notary-directory-card',
  standalone: true,
  imports: [DecimalPipe, TranslatePipe, AvatarComponent, ActionButtonComponent, CurrencyPipe],
  templateUrl: './notary-directory-card.component.html',
  styleUrl: './notary-directory-card.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotaryDirectoryCardComponent {
  readonly notary = input.required<NotaryDirectoryEntry>();

  readonly highlighted = input(false);

  readonly profileEnabled = input(false);

  readonly profileRequested = output<string>();

  readonly location = computed(() => {
    const notary = this.notary();

    return [...new Set([notary.city, notary.province].filter(Boolean))].join(' · ');
  });

  readonly rating = computed(() => {
    const rating = this.notary().rating;

    return typeof rating === 'number' && Number.isFinite(rating) && rating >= 0 && rating <= 5
      ? rating
      : null;
  });

  readonly languages = computed(() =>
    this.notary()
      .languages.map((language) => language.trim().toUpperCase())
      .filter(Boolean),
  );

  readonly contactHref = computed(() => {
    const email = this.notary().email?.trim();

    return email && /^[^\s@?&#]+@[^\s@?&#]+$/.test(email) ? `mailto:${email}` : null;
  });

  openProfile(): void {
    if (this.profileEnabled()) {
      this.profileRequested.emit(this.notary().id);
    }
  }
}

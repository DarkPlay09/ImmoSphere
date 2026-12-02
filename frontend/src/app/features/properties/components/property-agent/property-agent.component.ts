import { ChangeDetectionStrategy, Component, computed, input, signal } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

import { PropertySellerRatingComponent } from '../property-seller-rating/property-seller-rating.component';

@Component({
  selector: 'app-property-agent',
  imports: [PropertySellerRatingComponent, TranslatePipe],
  templateUrl: './property-agent.component.html',
  styleUrl: './property-agent.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PropertyAgentComponent {
  readonly contactEmail = input<string | null>(null);
  readonly contactPhone = input<string | null>(null);

  readonly phoneRevealed = signal(false);

  readonly mailtoHref = computed(() => {
    const email = this.contactEmail()?.trim();

    return email ? `mailto:${email}` : null;
  });

  readonly phoneHref = computed(() => {
    const phone = this.contactPhone()?.trim();
    if (!phone) return null;

    const dialable = phone.replace(/[^\d+]/g, '').replace(/(?!^)\+/g, '');

    return dialable ? `tel:${dialable}` : null;
  });

  revealPhone(): void {
    this.phoneRevealed.set(true);
  }
}

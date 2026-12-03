import { ChangeDetectionStrategy, Component, computed, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

import { resolveApiImageUrl } from '../../../../shared/properties/mappers/property-search.mapper';
import { AvatarComponent } from '../../../../shared/ui/avatar/avatar.component';
import { VendeurBienResponseDto } from '../../data-access/property-detail-response.model';
import { PropertySellerRatingComponent } from '../property-seller-rating/property-seller-rating.component';

@Component({
  selector: 'app-property-agent',
  imports: [AvatarComponent, PropertySellerRatingComponent, RouterLink, TranslatePipe],
  templateUrl: './property-agent.component.html',
  styleUrl: './property-agent.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PropertyAgentComponent {
  readonly contactEmail = input<string | null>(null);
  readonly contactPhone = input<string | null>(null);
  readonly seller = input<VendeurBienResponseDto | null>(null);

  /** Photo du vendeur servie par l'API ; `null` sans photo (l'avatar affiche alors les initiales). */
  readonly sellerPhoto = computed(() => resolveApiImageUrl(this.seller()?.photoProfil ?? null));

  /** Agence du vendeur (lien vers sa page) ; `null` pour un particulier. */
  readonly sellerAgency = computed(() => {
    const seller = this.seller();
    return seller?.agenceId != null && seller.nomAgence ? { id: seller.agenceId, name: seller.nomAgence } : null;
  });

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

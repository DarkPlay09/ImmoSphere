import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { ModalComponent } from '../../../../shared/ui/modal/modal.component';
import { AgencyListing } from '../../models/agency-listings.model';

/**
 * Confirmation de l'annulation de la vente d'un bien vendu (KAN-436), réservée au gestionnaire.
 * Explique que le bien repasse à « À vendre » tout en conservant les données, photos, ventes et avis.
 */
@Component({
  selector: 'app-agency-cancel-sale-dialog',
  standalone: true,
  imports: [TranslatePipe, AlertComponent, ModalComponent],
  templateUrl: './agency-cancel-sale-dialog.component.html',
  styleUrl: './agency-cancel-sale-dialog.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyCancelSaleDialogComponent {
  readonly listing = input<AgencyListing | null>(null);
  readonly submitting = input(false);
  readonly errorKey = input<string | null>(null);

  readonly confirmed = output<AgencyListing>();
  readonly cancelled = output<void>();

  confirm(): void {
    const current = this.listing();
    if (current && !this.submitting()) {
      this.confirmed.emit(current);
    }
  }
}

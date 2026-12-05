import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

import { pageCount, pageRange } from '../../pages/agency-listings/agency-listings-view';

/** Pied du tableau (maquette 336:808) : « Affichage de 1 à 6 sur 36 annonces », précédent, numéros, suivant. */
@Component({
  selector: 'app-agency-listings-pagination',
  standalone: true,
  imports: [TranslatePipe],
  templateUrl: './agency-listings-pagination.component.html',
  styleUrl: './agency-listings-pagination.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyListingsPaginationComponent {
  readonly page = input.required<number>();
  readonly pageSize = input.required<number>();
  readonly total = input.required<number>();
  readonly pageChange = output<number>();

  readonly pages = computed(() =>
    Array.from({ length: pageCount(this.total(), this.pageSize()) }, (_, index) => index + 1),
  );
  readonly range = computed(() => pageRange(this.page(), this.pageSize(), this.total()));
  readonly isFirst = computed(() => this.page() <= 1);
  readonly isLast = computed(() => this.page() >= this.pages().length);

  goTo(page: number): void {
    if (page >= 1 && page <= this.pages().length && page !== this.page()) {
      this.pageChange.emit(page);
    }
  }
}

import { ChangeDetectionStrategy, Component, ElementRef, computed, inject, input, output, signal, viewChild } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

import { AgencySubscriptionStatus } from '../../models/agency-subscription.model';

let nextMenuId = 0;

/**
 * Menu du bouton « Gérer mon abonnement » (UC24) : propose la résiliation lorsqu'une formule est active
 * et indique que le changement de formule n'est pas disponible sans mécanisme de souscription/paiement.
 * Clavier : Entrée/Espace ouvre, Flèches haut/bas déplacent le focus, Échap ou Tab ferme.
 */
@Component({
  selector: 'app-agency-subscription-manage-menu',
  standalone: true,
  imports: [TranslatePipe],
  templateUrl: './agency-subscription-manage-menu.component.html',
  styleUrl: './agency-subscription-manage-menu.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '(document:click)': 'onDocumentClick($event)',
  },
})
export class AgencySubscriptionManageMenuComponent {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  readonly subscriptionStatus = input<AgencySubscriptionStatus | null>(null);
  readonly disabled = input(false);
  readonly cancelRequested = output<void>();

  readonly open = signal(false);
  readonly menuId = `agency-subscription-manage-menu-${++nextMenuId}`;
  readonly canCancel = computed(() => this.subscriptionStatus() === 'ACTIVE');
  readonly cancelHintKey = computed(() =>
    this.subscriptionStatus() === 'CANCELLED'
      ? 'agencyManagement.subscription.manageMenu.alreadyCancelled'
      : 'agencyManagement.subscription.manageMenu.noActivePlan',
  );

  private readonly trigger = viewChild.required<ElementRef<HTMLButtonElement>>('trigger');
  private readonly cancelItem = viewChild<ElementRef<HTMLButtonElement>>('cancelItem');
  private readonly changeItem = viewChild<ElementRef<HTMLButtonElement>>('changeItem');

  toggle(): void {
    if (this.disabled()) {
      return;
    }
    if (this.open()) {
      this.close(true);
      return;
    }
    this.open.set(true);
    queueMicrotask(() => this.cancelItem()?.nativeElement.focus());
  }

  requestCancel(): void {
    if (!this.canCancel()) {
      return;
    }
    this.close(true);
    this.cancelRequested.emit();
  }

  onMenuKeydown(event: KeyboardEvent): void {
    if (event.key === 'Escape') {
      event.preventDefault();
      this.close(true);
    } else if (event.key === 'Tab') {
      this.close(false);
    } else if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
      event.preventDefault();
      const first = this.cancelItem()?.nativeElement;
      const second = this.changeItem()?.nativeElement;
      const next = document.activeElement === first ? second : first;
      next?.focus();
    }
  }

  onDocumentClick(event: MouseEvent): void {
    if (this.open() && !this.host.nativeElement.contains(event.target as Node)) {
      this.close(false);
    }
  }

  private close(returnFocus: boolean): void {
    this.open.set(false);
    if (returnFocus) {
      this.trigger().nativeElement.focus();
    }
  }
}

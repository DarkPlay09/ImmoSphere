import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  Injector,
  afterNextRender,
  computed,
  inject,
  input,
  output,
  signal,
  viewChild,
  viewChildren,
} from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

import { AgencySubscriptionStatus } from '../../models/agency-subscription.model';

let nextMenuId = 0;

/**
 * Menu du bouton « Gérer mon abonnement » (UC24) : propose le renouvellement (US 24.4) et la résiliation lorsqu'une
 * formule est active ; le changement de formule reste indisponible (hors périmètre).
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
  private readonly injector = inject(Injector);

  readonly subscriptionStatus = input<AgencySubscriptionStatus | null>(null);
  readonly disabled = input(false);
  readonly cancelRequested = output<void>();
  readonly renewRequested = output<void>();

  readonly open = signal(false);
  readonly menuId = `agency-subscription-manage-menu-${++nextMenuId}`;
  readonly hasActivePlan = computed(() => this.subscriptionStatus() === 'ACTIVE');
  readonly inactiveHintKey = computed(() =>
    this.subscriptionStatus() === 'CANCELLED'
      ? 'agencyManagement.subscription.manageMenu.alreadyCancelled'
      : 'agencyManagement.subscription.manageMenu.noActivePlan',
  );

  private readonly trigger = viewChild.required<ElementRef<HTMLButtonElement>>('trigger');
  private readonly items = viewChildren<ElementRef<HTMLButtonElement>>('menuItem');

  toggle(): void {
    if (this.disabled()) {
      return;
    }
    if (this.open()) {
      this.close(true);
      return;
    }
    this.open.set(true);
    // Le focus va sur la première entrée une fois le menu rendu (une micro-tâche passerait avant le rendu).
    afterNextRender(() => this.items()[0]?.nativeElement.focus(), { injector: this.injector });
  }

  requestRenew(): void {
    if (!this.hasActivePlan()) {
      return;
    }
    this.close(true);
    this.renewRequested.emit();
  }

  requestCancel(): void {
    if (!this.hasActivePlan()) {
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
      this.moveFocus(event.key === 'ArrowDown' ? 1 : -1);
    }
  }

  onDocumentClick(event: MouseEvent): void {
    if (this.open() && !this.host.nativeElement.contains(event.target as Node)) {
      this.close(false);
    }
  }

  /** Déplace le focus vers l'entrée suivante ou précédente, en bouclant. */
  private moveFocus(step: number): void {
    const items = this.items().map((item) => item.nativeElement);
    const current = items.findIndex((item) => item === document.activeElement);
    items[(current + step + items.length) % items.length]?.focus();
  }

  private close(returnFocus: boolean): void {
    this.open.set(false);
    if (returnFocus) {
      this.trigger().nativeElement.focus();
    }
  }
}

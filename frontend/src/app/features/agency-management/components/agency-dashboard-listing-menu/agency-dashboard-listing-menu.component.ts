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
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

import { AgencyListing } from '../../models/agency-listings.model';
import {
  DashboardListingActionId,
  visibleDashboardListingActions,
} from './agency-dashboard-listing-menu.utils';

let nextListingMenuId = 0;

const MENU_OFFSET_PX = 4;
const ESTIMATED_ITEM_HEIGHT_PX = 40;
const MENU_VERTICAL_PADDING_PX = 16;

/**
 * Menu « ⋮ » d'une annonce du tableau de bord de l'agence (N5 / D2).
 * Position fixe pour éviter tout rognage par le défilement horizontal du tableau ;
 * clavier complet (Entrée/Espace, flèches haut/bas, Début/Fin, Échap avec retour du focus).
 */
@Component({
  selector: 'app-agency-dashboard-listing-menu',
  standalone: true,
  imports: [RouterLink, TranslatePipe],
  templateUrl: './agency-dashboard-listing-menu.component.html',
  styleUrl: './agency-dashboard-listing-menu.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '(document:click)': 'onDocumentClick($event)',
    '(window:resize)': 'closeWithoutFocus()',
    '(window:scroll)': 'closeWithoutFocus()',
  },
})
export class AgencyDashboardListingMenuComponent {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injector = inject(Injector);

  readonly listing = input.required<AgencyListing>();
  readonly isManager = input(false);
  readonly canReassign = input<boolean | null>(null);
  readonly showUnpublish = input(true);
  readonly actionSelected = output<DashboardListingActionId>();

  readonly actions = computed(() =>
    visibleDashboardListingActions(this.listing(), this.isManager(), {
      canReassign: this.canReassign() ?? this.isManager(),
      showUnpublish: this.showUnpublish(),
    }),
  );
  readonly hasActions = computed(() => this.actions().length > 0);
  readonly open = signal(false);
  readonly position = signal({ top: 0, right: 0 });
  readonly menuId = `agency-dashboard-listing-menu-${++nextListingMenuId}`;

  private readonly trigger = viewChild.required<ElementRef<HTMLButtonElement>>('trigger');
  private readonly list = viewChild<ElementRef<HTMLElement>>('list');

  toggle(): void {
    if (!this.hasActions()) {
      return;
    }
    if (this.open()) {
      this.close(true);
      return;
    }
    const bounds = this.trigger().nativeElement.getBoundingClientRect();
    const estimatedHeight = this.actions().length * ESTIMATED_ITEM_HEIGHT_PX + MENU_VERTICAL_PADDING_PX;
    const viewportHeight = window.innerHeight || document.documentElement.clientHeight;
    const fitsBelow = bounds.bottom + MENU_OFFSET_PX + estimatedHeight <= viewportHeight;
    const top = fitsBelow
      ? bounds.bottom + MENU_OFFSET_PX
      : Math.max(8, bounds.top - MENU_OFFSET_PX - estimatedHeight);
    this.position.set({
      top,
      right: Math.max(8, document.documentElement.clientWidth - bounds.right),
    });
    this.open.set(true);
    afterNextRender(() => this.focusItem(0), { injector: this.injector });
  }

  select(action: DashboardListingActionId): void {
    this.close(true);
    this.actionSelected.emit(action);
  }

  onNavigate(): void {
    this.close(false);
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
    } else if (event.key === 'Home') {
      event.preventDefault();
      this.focusItem(0);
    } else if (event.key === 'End') {
      event.preventDefault();
      this.focusItem(-1);
    }
  }

  onDocumentClick(event: MouseEvent): void {
    if (this.open() && !this.host.nativeElement.contains(event.target as Node)) {
      this.close(false);
    }
  }

  closeWithoutFocus(): void {
    if (this.open()) {
      this.close(false);
    }
  }

  private focusItem(index: number): void {
    const items = this.menuItems();
    if (items.length === 0) {
      return;
    }
    const target = index < 0 ? items[items.length - 1] : items[index];
    target?.focus();
  }

  private moveFocus(step: number): void {
    const items = this.menuItems();
    if (items.length === 0) {
      return;
    }
    const current = items.indexOf(document.activeElement as HTMLElement);
    items[(current + step + items.length) % items.length]?.focus();
  }

  private menuItems(): HTMLElement[] {
    return Array.from(this.list()?.nativeElement.querySelectorAll<HTMLElement>('[role="menuitem"]') ?? []);
  }

  private close(returnFocus: boolean): void {
    this.open.set(false);
    if (returnFocus) {
      this.trigger().nativeElement.focus();
    }
  }
}

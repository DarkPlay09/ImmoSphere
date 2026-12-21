import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  Injector,
  afterNextRender,
  inject,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

let nextMenuId = 0;

/** Écart entre le bouton « ⋮ » et le menu. */
const MENU_OFFSET_PX = 4;

/**
 * Menu « ⋮ » d'une ligne de l'équipe (UC27). « Définir comme gestionnaire » (US 27.3) est inactive pour un agent
 * déjà gestionnaire ; « Retirer de l'équipe » l'est pour la ligne de l'utilisateur connecté.
 * Clavier : Entrée ou Espace ouvre, flèches haut et bas passent d'une entrée à l'autre, Échap ou Tab ferme.
 */
@Component({
  selector: 'app-agency-team-row-menu',
  standalone: true,
  imports: [TranslatePipe],
  templateUrl: './agency-team-row-menu.component.html',
  styleUrl: './agency-team-row-menu.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '(document:click)': 'onDocumentClick($event)',
    '(window:resize)': 'closeWithoutFocus()',
    '(window:scroll)': 'closeWithoutFocus()',
  },
})
export class AgencyTeamRowMenuComponent {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injector = inject(Injector);

  readonly memberName = input.required<string>();
  readonly removable = input(true);
  /** Faux pour un agent déjà gestionnaire. */
  readonly promotable = input(true);
  /** Vrai uniquement pour un autre gestionnaire de la même agence (N4 / D1). */
  readonly demotable = input(false);
  readonly removeRequested = output<void>();
  readonly promoteRequested = output<void>();
  readonly demoteRequested = output<void>();

  readonly open = signal(false);
  /** Position fixe sous le bouton : le tableau défile horizontalement et rognerait un menu absolu. */
  readonly position = signal({ top: 0, right: 0 });
  readonly menuId = `agency-team-row-menu-${++nextMenuId}`;

  private readonly trigger = viewChild.required<ElementRef<HTMLButtonElement>>('trigger');
  private readonly firstItem = viewChild<ElementRef<HTMLButtonElement>>('firstItem');
  private readonly list = viewChild<ElementRef<HTMLElement>>('list');

  toggle(): void {
    if (this.open()) {
      this.close(true);
      return;
    }
    const bounds = this.trigger().nativeElement.getBoundingClientRect();
    this.position.set({ top: bounds.bottom + MENU_OFFSET_PX, right: document.documentElement.clientWidth - bounds.right });
    this.open.set(true);
    // Le focus va sur la première entrée une fois le menu rendu (une micro-tâche passerait avant le rendu).
    afterNextRender(() => this.firstItem()?.nativeElement.focus(), { injector: this.injector });
  }

  remove(): void {
    if (!this.removable()) {
      return;
    }
    // Le focus revient au bouton « ⋮ » : la confirmation qui s'ouvre l'y rendra à sa fermeture.
    this.close(true);
    this.removeRequested.emit();
  }

  promote(): void {
    if (!this.promotable()) {
      return;
    }
    this.close(true);
    this.promoteRequested.emit();
  }

  demote(): void {
    if (!this.demotable()) {
      return;
    }
    this.close(true);
    this.demoteRequested.emit();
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

  closeWithoutFocus(): void {
    if (this.open()) {
      this.close(false);
    }
  }

  /** Passe à l'entrée suivante ou précédente, en revenant au début après la dernière. */
  private moveFocus(step: number): void {
    const items = Array.from(this.list()?.nativeElement.querySelectorAll<HTMLElement>('[role="menuitem"]') ?? []);
    const current = items.indexOf(document.activeElement as HTMLElement);
    items[(current + step + items.length) % items.length]?.focus();
  }

  private close(returnFocus: boolean): void {
    this.open.set(false);
    if (returnFocus) {
      this.trigger().nativeElement.focus();
    }
  }
}

import { ChangeDetectionStrategy, Component, ElementRef, inject, input, output, signal, viewChild } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

let nextMenuId = 0;

/** Écart entre le bouton « ⋮ » et le menu. */
const MENU_OFFSET_PX = 4;

/**
 * Menu « ⋮ » d'une ligne de l'équipe (UC27). Seule l'entrée « Retirer de l'équipe » existe : elle est inactive
 * pour la ligne de l'utilisateur connecté. Clavier : Entrée ou Espace ouvre, Échap ou Tab ferme.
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

  readonly memberName = input.required<string>();
  readonly removable = input(true);
  readonly removeRequested = output<void>();

  readonly open = signal(false);
  /** Position fixe sous le bouton : le tableau défile horizontalement et rognerait un menu absolu. */
  readonly position = signal({ top: 0, right: 0 });
  readonly menuId = `agency-team-row-menu-${++nextMenuId}`;

  private readonly trigger = viewChild.required<ElementRef<HTMLButtonElement>>('trigger');
  private readonly firstItem = viewChild<ElementRef<HTMLButtonElement>>('firstItem');

  toggle(): void {
    if (this.open()) {
      this.close(true);
      return;
    }
    const bounds = this.trigger().nativeElement.getBoundingClientRect();
    this.position.set({ top: bounds.bottom + MENU_OFFSET_PX, right: document.documentElement.clientWidth - bounds.right });
    this.open.set(true);
    // Le menu vient d'être rendu : le focus va sur sa première entrée.
    queueMicrotask(() => this.firstItem()?.nativeElement.focus());
  }

  remove(): void {
    if (!this.removable()) {
      return;
    }
    // Le focus revient au bouton « ⋮ » : la confirmation qui s'ouvre l'y rendra à sa fermeture.
    this.close(true);
    this.removeRequested.emit();
  }

  onMenuKeydown(event: KeyboardEvent): void {
    if (event.key === 'Escape') {
      event.preventDefault();
      this.close(true);
    } else if (event.key === 'Tab') {
      this.close(false);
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

  private close(returnFocus: boolean): void {
    this.open.set(false);
    if (returnFocus) {
      this.trigger().nativeElement.focus();
    }
  }
}

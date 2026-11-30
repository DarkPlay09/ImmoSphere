import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';

import { NgTemplateOutlet } from '@angular/common';

import { IsActiveMatchOptions, RouterLink, RouterLinkActive } from '@angular/router';

import { TranslatePipe } from '@ngx-translate/core';

@Component({
  selector: 'app-management-sidebar-link',
  standalone: true,

  imports: [NgTemplateOutlet, RouterLink, RouterLinkActive, TranslatePipe],

  templateUrl: './management-sidebar-link.component.html',
  styleUrl: './management-sidebar-link.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ManagementSidebarLinkComponent {
  // ==========================================
  // CONFIGURATION DU LIEN
  // ==========================================

  readonly labelKey = input.required<string>();

  readonly route = input.required<string | null>();

  readonly iconSrc = input<string | null>(null);

  readonly exact = input(true);

  readonly disabled = input(false);

  // ==========================================
  // COMPTEUR
  // ==========================================

  readonly count = input<number | null>(null);

  readonly badgeTone = input<'primary' | 'danger'>('primary');

  // ==========================================
  // ÉVÉNEMENTS
  // ==========================================

  readonly linkSelected = output<void>();

  // ==========================================
  // ROUTE DISPONIBLE
  // ==========================================

  readonly linkRoute = computed(() => {
    const route = this.route();

    if (this.disabled() || !route?.trim()) {
      return null;
    }

    return route;
  });

  // ==========================================
  // CONFIGURATION DE LA ROUTE ACTIVE
  // ==========================================

  readonly activeMatchOptions = computed<IsActiveMatchOptions>(() => ({
    paths: this.exact() ? 'exact' : 'subset',
    queryParams: 'ignored',
    matrixParams: 'ignored',
    fragment: 'ignored',
  }));

  // ==========================================
  // VALIDATION DU COMPTEUR
  // ==========================================

  readonly badgeCount = computed(() => {
    const count = this.count();

    if (count === null || !Number.isSafeInteger(count) || count <= 0) {
      return 0;
    }

    return count;
  });

  readonly badgeLabel = computed(() => {
    const count = this.badgeCount();

    return count > 99 ? '99+' : String(count);
  });

  // ==========================================
  // SÉLECTION DU LIEN
  // ==========================================

  onLinkClick(event: MouseEvent): void {
    if (
      !this.linkRoute() ||
      event.button !== 0 ||
      event.ctrlKey ||
      event.metaKey ||
      event.shiftKey ||
      event.altKey
    ) {
      return;
    }

    this.linkSelected.emit();
  }
}

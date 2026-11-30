import { DOCUMENT } from '@angular/common';

import {
  afterRenderEffect,
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  effect,
  ElementRef,
  inject,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';

import { TranslatePipe } from '@ngx-translate/core';

@Component({
  selector: 'app-management-layout',

  standalone: true,

  imports: [TranslatePipe],

  templateUrl: './management-layout.component.html',
  styleUrl: './management-layout.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ManagementLayoutComponent {
  private readonly document = inject(DOCUMENT);

  private readonly destroyRef = inject(DestroyRef);

  // ==========================================
  // CONFIGURATION DE LA SIDEBAR
  // ==========================================

  readonly sidebarOpen = input(false);

  readonly sidebarCloseRequested = output<void>();

  // ==========================================
  // DÉTECTION DU MODE MOBILE
  // ==========================================

  private readonly mobileState = signal(false);

  readonly isMobile = this.mobileState.asReadonly();

  readonly mobileDrawerOpen = computed(() => this.isMobile() && this.sidebarOpen());

  // ==========================================
  // RÉFÉRENCES DOM
  // ==========================================

  private readonly headerArea = viewChild<ElementRef<HTMLElement>>('headerArea');

  private readonly sidebarPanel = viewChild<ElementRef<HTMLElement>>('sidebarPanel');

  private readonly closeButton = viewChild<ElementRef<HTMLButtonElement>>('closeButton');

  private drawerWasOpen = false;

  constructor() {
    this.initializeViewport();

    // ==========================================
    // BLOCAGE DU DÉFILEMENT DE LA PAGE
    // ==========================================

    effect((onCleanup) => {
      if (!this.mobileDrawerOpen()) {
        return;
      }

      const body = this.document.body;

      const previousOverflow = body.style.overflow;

      body.style.overflow = 'hidden';

      onCleanup(() => {
        body.style.overflow = previousOverflow;
      });
    });

    // ==========================================
    // GESTION DU FOCUS APRÈS AFFICHAGE
    // ==========================================

    afterRenderEffect(() => {
      const open = this.mobileDrawerOpen();

      const close = this.closeButton()?.nativeElement;

      const header = this.headerArea()?.nativeElement;

      if (open === this.drawerWasOpen) {
        return;
      }

      this.drawerWasOpen = open;

      if (open) {
        close?.focus();

        return;
      }

      if (this.isMobile()) {
        header?.querySelector<HTMLButtonElement>('[aria-controls="management-sidebar"]')?.focus();
      }
    });
  }

  // ==========================================
  // INITIALISATION DU RESPONSIVE
  // ==========================================

  private initializeViewport(): void {
    const view = this.document.defaultView;

    if (typeof view?.matchMedia !== 'function') {
      return;
    }

    const media = view.matchMedia('(max-width: 900px)');

    this.mobileState.set(media.matches);

    const listener = (event: MediaQueryListEvent): void => {
      this.mobileState.set(event.matches);

      if (!event.matches && this.sidebarOpen()) {
        this.sidebarCloseRequested.emit();
      }
    };

    media.addEventListener('change', listener);

    this.destroyRef.onDestroy(() => {
      media.removeEventListener('change', listener);
    });
  }

  // ==========================================
  // FERMETURE DE LA SIDEBAR
  // ==========================================

  requestSidebarClose(): void {
    if (!this.mobileDrawerOpen()) {
      return;
    }

    this.sidebarCloseRequested.emit();
  }

  // ==========================================
  // NAVIGATION AU CLAVIER
  // ==========================================

  onDrawerKeydown(event: KeyboardEvent): void {
    if (!this.mobileDrawerOpen()) {
      return;
    }

    if (event.key === 'Escape') {
      event.preventDefault();
      event.stopPropagation();

      this.requestSidebarClose();

      return;
    }

    if (event.key !== 'Tab') {
      return;
    }

    this.trapFocus(event);
  }

  // ==========================================
  // MAINTIEN DU FOCUS DANS LE PANNEAU
  // ==========================================

  private trapFocus(event: KeyboardEvent): void {
    const panel = this.sidebarPanel()?.nativeElement;

    if (!panel) {
      return;
    }

    const selector = [
      'a[href]',
      'button:not([disabled])',
      'input:not([disabled])',
      'select:not([disabled])',
      'textarea:not([disabled])',
      '[tabindex]:not([tabindex="-1"])',
    ].join(',');

    const focusable = Array.from(panel.querySelectorAll<HTMLElement>(selector)).filter(
      (element) =>
        element.tabIndex >= 0 && element.getClientRects().length > 0 && !element.closest('[inert]'),
    );

    if (focusable.length === 0) {
      event.preventDefault();

      return;
    }

    const first = focusable[0];

    const last = focusable[focusable.length - 1];

    const active = this.document.activeElement;

    if (!panel.contains(active)) {
      event.preventDefault();

      (event.shiftKey ? last : first).focus();

      return;
    }

    if (event.shiftKey && active === first) {
      event.preventDefault();

      last.focus();
    } else if (!event.shiftKey && active === last) {
      event.preventDefault();

      first.focus();
    }
  }
}

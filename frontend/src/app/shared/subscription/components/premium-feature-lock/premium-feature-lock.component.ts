import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  HostListener,
  computed,
  inject,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

import type { AccountSubscriptionStatus } from '../../../../features/agency-management/models/agency-subscription.model';

/** Rôle utilisateur déterminant l'action proposée dans l'explication du cadenas (KAN-434, D4). */
export type PremiumLockRole = 'manager' | 'agent' | 'personal';

/** Variante visuelle : bouton icône isolé (ex. carte photo) ou déclencheur compact en ligne. */
export type PremiumLockVariant = 'icon' | 'inline';

let nextLockId = 0;

/** Résout le rôle du cadenas à partir du statut d'abonnement renvoyé par `/api/abonnement/statut`. */
export function resolvePremiumLockRole(status: AccountSubscriptionStatus | null): PremiumLockRole {
  if (status?.isAgencyManager) {
    return 'manager';
  }
  if (status?.isAgencyMember) {
    return 'agent';
  }
  return 'personal';
}

/**
 * Composant réutilisable de cadenas pour les fonctionnalités réservées à Premium (KAN-434).
 * Affiche une explication courte au clic, au toucher et au focus clavier, se ferme à Échap,
 * propose « Découvrir Premium » au gestionnaire / particulier et invite l'agent simple à
 * solliciter son gestionnaire sans lien vers la page Abonnement (D4).
 */
@Component({
  selector: 'app-premium-feature-lock',
  standalone: true,
  imports: [RouterLink, TranslatePipe],
  templateUrl: './premium-feature-lock.component.html',
  styleUrl: './premium-feature-lock.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PremiumFeatureLockComponent {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly triggerButton = viewChild<ElementRef<HTMLButtonElement>>('triggerButton');

  readonly role = input<PremiumLockRole>('personal');
  readonly variant = input<PremiumLockVariant>('icon');
  readonly ariaLabelKey = input<string>('subscriptionLock.ariaLabel');
  /** Si vrai, « Découvrir Premium » émet `discoverClicked` au lieu de naviguer (utile sur la page Abonnement). */
  readonly useActionEvent = input(false);
  readonly align = input<'start' | 'end'>('end');

  readonly discoverClicked = output<void>();

  readonly descriptionId = `premium-lock-desc-${++nextLockId}`;
  readonly open = signal(false);

  private pointerInitiated = false;
  private suppressNextFocusOpen = false;

  readonly isAgent = computed(() => this.role() === 'agent');
  readonly subscriptionRoute = computed<string | null>(() => {
    const currentRole = this.role();
    if (currentRole === 'manager') {
      return '/agency/subscription';
    }
    if (currentRole === 'personal') {
      return '/account/subscription';
    }
    return null;
  });

  onPointerDown(): void {
    this.pointerInitiated = true;
  }

  onTriggerFocus(): void {
    if (this.suppressNextFocusOpen) {
      this.suppressNextFocusOpen = false;
      return;
    }
    if (!this.pointerInitiated) {
      this.open.set(true);
    }
  }

  onTriggerClick(): void {
    this.pointerInitiated = false;
    this.open.update((current) => !current);
  }

  onDiscoverClick(): void {
    this.open.set(false);
    this.discoverClicked.emit();
  }

  onHostFocusOut(event: FocusEvent): void {
    const next = event.relatedTarget;
    if (next instanceof Node && this.host.nativeElement.contains(next)) {
      return;
    }
    this.open.set(false);
  }

  @HostListener('document:keydown.escape')
  onEscapeKey(): void {
    if (!this.open()) {
      return;
    }
    this.open.set(false);
    const button = this.triggerButton()?.nativeElement;
    if (button && document.activeElement !== button) {
      this.suppressNextFocusOpen = true;
      button.focus();
      this.suppressNextFocusOpen = false;
    }
  }

  @HostListener('document:click', ['$event'])
  onDocumentClick(event: MouseEvent): void {
    if (!this.open()) {
      return;
    }
    const target = event.target;
    if (target instanceof Node && !this.host.nativeElement.contains(target)) {
      this.open.set(false);
    }
  }
}

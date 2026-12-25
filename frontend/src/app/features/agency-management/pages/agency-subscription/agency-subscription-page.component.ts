import { SubscriptionPaymentReturnComponent } from './subscription-payment-return.component';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  Injector,
  afterNextRender,
  computed,
  inject,
  input,
  signal,
  viewChild,
} from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { Observable, catchError, map, of, switchMap, tap } from 'rxjs';

import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { ConfirmDialogComponent } from '../../../../shared/ui/confirm-dialog/confirm-dialog.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';
import { AgencySubscriptionCapacitiesComponent } from '../../components/agency-subscription-capacities/agency-subscription-capacities.component';
import {
  AgencySubscriptionCheckoutDialogComponent,
  CheckoutCloseResult,
} from '../../components/agency-subscription-checkout-dialog/agency-subscription-checkout-dialog.component';
import { AgencySubscriptionManageMenuComponent } from '../../components/agency-subscription-manage-menu/agency-subscription-manage-menu.component';
import {
  AgencySubscriptionPlansDialogComponent,
  PlanSubscriptionRequest,
} from '../../components/agency-subscription-plans-dialog/agency-subscription-plans-dialog.component';
import { SUBSCRIPTION_API } from '../../data-access/agency-subscription.service';
import { loadErrorKey } from '../../forms/agency-api-errors';
import {
  AgencySubscription,
  AgencySubscriptionStatus,
} from '../../models/agency-subscription.model';
import {
  SUBSCRIPTION_KEYS,
  cancelErrorKey,
  commitmentText,
  isCancelConflict,
  renewalText,
} from './agency-subscription-view';

type SubscriptionResult = { subscription: AgencySubscription } | { errorKey: string };

/** Parcours payant en cours : souscription d'une formule choisie ou renouvellement de l'abonnement actif. */
type CheckoutRequest = ({ mode: 'subscribe' } & PlanSubscriptionRequest) | { mode: 'renew' };

/**
 * Abonnement de l'agence (UC26, US 26.7 + UC24, maquette 336:6406) : formule en cours, catalogue des formules,
 * souscription et renouvellement avec paiement simulé (US 24.2 et 24.4), résiliation avec confirmation et
 * capacités de diffusion. Changement de formule et options de facturation restent hors périmètre.
 */
@Component({
  selector: 'app-agency-subscription-page',
  standalone: true,
  imports: [
    SubscriptionPaymentReturnComponent,
    NgTemplateOutlet,
    TranslatePipe,
    AlertComponent,
    ConfirmDialogComponent,
    LoadingStateComponent,
    AgencySubscriptionCapacitiesComponent,
    AgencySubscriptionCheckoutDialogComponent,
    AgencySubscriptionManageMenuComponent,
    AgencySubscriptionPlansDialogComponent,
  ],
  templateUrl: './agency-subscription-page.component.html',
  styleUrl: './agency-subscription-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencySubscriptionPageComponent {
  private readonly api = inject(SUBSCRIPTION_API);
  private readonly translate = inject(TranslateService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly injector = inject(Injector);

  /** Contexte d'affichage : agence (par défaut) ou propriétaire particulier (A5). */
  readonly scope = input<'agency' | 'personal'>('agency');
  readonly isAgencyScope = computed(() => this.scope() === 'agency');

  private readonly plansButton = viewChild<ElementRef<HTMLButtonElement>>('plansButton');
  /** Bouton qui a ouvert la fenêtre en cours : il retrouve le focus à la fermeture. */
  private dialogOrigin: HTMLElement | null = null;

  readonly loading = signal(true);
  readonly errorKey = signal<string | null>(null);
  readonly data = signal<AgencySubscription | null>(null);

  readonly plansDialogOpen = signal(false);
  readonly cancelDialogOpen = signal(false);
  readonly cancelling = signal(false);
  readonly cancelErrorKey = signal<string | null>(null);
  readonly cancelSucceeded = signal(false);
  readonly announcementKey = signal<string | null>(null);
  readonly checkout = signal<CheckoutRequest | null>(null);

  /** Statut courant (`ACTIVE`, `CANCELLED` ou `null` sans souscription). */
  readonly subscriptionStatus = computed<AgencySubscriptionStatus | null>(
    () => this.data()?.subscription?.status ?? null,
  );

  /** Les options de formule n'ont de sens que pour une formule active (masquées sans formule ou après résiliation). */
  readonly hasActivePlan = computed(() => this.subscriptionStatus() === 'ACTIVE');

  /** Formule en cours (active ou résiliée) et ses textes ; `null` sans souscription. */
  readonly plan = computed(() => {
    const plan = this.data()?.subscription;
    const language = this.translate.currentLang();
    return plan
      ? {
          ...plan,
          commitment: commitmentText(plan, language),
          renewal: renewalText(plan, language),
        }
      : null;
  });

  readonly cancelDialogParams = computed(() => ({
    planName: this.data()?.subscription?.planName ?? '',
  }));

  private readonly attempt = signal(0);

  constructor() {
    toObservable(this.attempt)
      .pipe(
        tap(() => this.startLoading()),
        switchMap(() => this.load()),
        takeUntilDestroyed(),
      )
      .subscribe((result) => this.showResult(result));
  }

  retry(): void {
    this.attempt.update((attempt) => attempt + 1);
  }

  openPlansDialog(): void {
    this.dialogOrigin =
      document.activeElement instanceof HTMLElement ? document.activeElement : null;
    this.plansDialogOpen.set(true);
  }

  closePlansDialog(): void {
    this.plansDialogOpen.set(false);
    this.restoreFocus();
  }

  /** La formule choisie remplace le catalogue par le parcours de souscription. */
  startSubscription(request: PlanSubscriptionRequest): void {
    if (this.hasActivePlan()) return;
    if (!this.plansDialogOpen()) {
      this.dialogOrigin =
        document.activeElement instanceof HTMLElement ? document.activeElement : null;
    }
    this.plansDialogOpen.set(false);
    this.checkout.set({ mode: 'subscribe', ...request });
  }

  startRenewal(): void {
    if (this.subscriptionStatus() !== 'ACTIVE') {
      return;
    }
    this.dialogOrigin =
      document.activeElement instanceof HTMLElement ? document.activeElement : null;
    this.checkout.set({ mode: 'renew' });
  }

  /** Paiement confirmé : la page affiche aussitôt l'abonnement renvoyé par le serveur (dates et quota). */
  onCheckoutCompleted(updated: AgencySubscription): void {
    this.data.set(updated);
    this.cancelSucceeded.set(false);
  }

  /** Après un conflit ou une erreur technique, l'état de l'abonnement est relu. */
  closeCheckout(result: CheckoutCloseResult): void {
    this.checkout.set(null);
    if (result === 'refresh') {
      this.retry();
    }
    this.restoreFocus();
  }

  askCancellation(): void {
    if (this.subscriptionStatus() !== 'ACTIVE') {
      return;
    }
    this.cancelErrorKey.set(null);
    this.cancelDialogOpen.set(true);
  }

  closeCancelDialog(): void {
    if (this.cancelling()) {
      return;
    }
    this.cancelDialogOpen.set(false);
    this.cancelErrorKey.set(null);
  }

  confirmCancellation(): void {
    if (this.cancelling() || !this.cancelDialogOpen()) {
      return;
    }

    this.cancelling.set(true);
    this.cancelErrorKey.set(null);
    this.api
      .cancelSubscription()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (updated) => this.onCancelSuccess(updated),
        error: (error: unknown) => this.onCancelError(error),
      });
  }

  private onCancelSuccess(updated: AgencySubscription): void {
    this.cancelling.set(false);
    this.cancelDialogOpen.set(false);
    this.data.set(updated);
    this.cancelSucceeded.set(true);
    this.announcementKey.set(`${SUBSCRIPTION_KEYS}.cancelSuccess.announcement`);
  }

  private onCancelError(error: unknown): void {
    this.cancelling.set(false);
    this.cancelErrorKey.set(cancelErrorKey(error));
    if (isCancelConflict(error)) {
      this.retry();
    }
  }

  private restoreFocus(): void {
    const origin = this.dialogOrigin?.isConnected
      ? this.dialogOrigin
      : this.plansButton()?.nativeElement;
    this.dialogOrigin = null;
    // Après le rendu : la fenêtre fermée est retirée du DOM, sinon elle emporterait le focus.
    afterNextRender(() => origin?.focus(), { injector: this.injector });
  }

  private load(): Observable<SubscriptionResult> {
    return this.api.getSubscription().pipe(
      map((subscription): SubscriptionResult => ({ subscription })),
      catchError((error: unknown) =>
        of<SubscriptionResult>({ errorKey: loadErrorKey(error, SUBSCRIPTION_KEYS) }),
      ),
    );
  }

  private startLoading(): void {
    this.loading.set(true);
    this.errorKey.set(null);
  }

  private showResult(result: SubscriptionResult): void {
    this.loading.set(false);
    if ('errorKey' in result) {
      this.errorKey.set(result.errorKey);
    } else {
      this.data.set(result.subscription);
    }
  }
}

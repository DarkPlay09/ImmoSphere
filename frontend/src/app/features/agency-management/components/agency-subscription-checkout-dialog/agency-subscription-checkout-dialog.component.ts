import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  Injector,
  OnInit,
  afterNextRender,
  computed,
  inject,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';

import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';
import { ModalComponent } from '../../../../shared/ui/modal/modal.component';
import { SUBSCRIPTION_API } from '../../data-access/agency-subscription.service';
import {
  AgencyAvailablePlan,
  AgencyPlansCatalogue,
  AgencySubscription,
  AgencySubscriptionPlan,
} from '../../models/agency-subscription.model';
import {
  CHECKOUT_KEYS,
  CheckoutMode,
  CheckoutOffer,
  checkoutFailure,
  renewOffer,
  subscribeOffer,
  todayIso,
} from '../../pages/agency-subscription/agency-subscription-checkout';
import {
  formatPlanDate,
  listingQuotaState,
} from '../../pages/agency-subscription/agency-subscription-view';
import { AgencySubscriptionSummaryComponent } from '../agency-subscription-summary/agency-subscription-summary.component';

/** Étapes du parcours : récapitulatif, paiement simulé, puis succès, refus (6a), conflit ou erreur technique (6b). */
export type CheckoutStep =
  'loading' | 'summary' | 'payment' | 'success' | 'declined' | 'conflict' | 'error';

/** À la fermeture : `refresh` demande à la page de relire l'état de l'abonnement (conflit ou erreur). */
export type CheckoutCloseResult = 'unchanged' | 'refresh';

let nextCheckoutId = 0;

/**
 * Souscription ou renouvellement de l'abonnement (UC24, US 24.2 et 24.4), sans cadre Figma dédié : même habillage
 * que les modales de l'UC24. Le paiement est simulé, aucun champ bancaire n'est affiché ; quand le serveur
 * l'autorise, un choix « accepté / refusé » permet de montrer le scénario de refus. Annuler n'appelle aucune route.
 */
@Component({
  selector: 'app-agency-subscription-checkout-dialog',
  standalone: true,
  imports: [
    TranslatePipe,
    AlertComponent,
    LoadingStateComponent,
    ModalComponent,
    AgencySubscriptionSummaryComponent,
  ],
  templateUrl: './agency-subscription-checkout-dialog.component.html',
  styleUrl: './agency-subscription-checkout-dialog.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencySubscriptionCheckoutDialogComponent implements OnInit {
  private readonly api = inject(SUBSCRIPTION_API);
  private readonly translate = inject(TranslateService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly injector = inject(Injector);

  readonly mode = input.required<CheckoutMode>();
  /** Formule choisie (souscription) ; le renouvellement relit la formule actuelle dans le catalogue. */
  readonly plan = input<AgencyAvailablePlan | null>(null);
  /** Souscription active à prolonger (renouvellement). */
  readonly currentPlan = input<AgencySubscriptionPlan | null>(null);
  readonly paymentSimulationEnabled = input(false);
  /** Annonces actuellement publiées par l'agence, comparées à la limite de la formule choisie (I2). */
  readonly publishedListingsCount = input(0);

  readonly completed = output<AgencySubscription>();
  readonly closed = output<CheckoutCloseResult>();

  readonly step = signal<CheckoutStep>('summary');
  readonly processing = signal(false);
  readonly failureKey = signal<string | null>(null);
  readonly simulateDecline = signal(false);
  readonly simulationId = `agency-subscription-checkout-${++nextCheckoutId}-simulation`;

  private readonly catalogue = signal<AgencyPlansCatalogue | null>(null);
  private readonly result = signal<AgencySubscription | null>(null);
  private readonly primaryAction = viewChild<ElementRef<HTMLButtonElement>>('primaryAction');

  readonly keys = computed(() => `${CHECKOUT_KEYS}.${this.mode()}`);

  readonly simulationAvailable = computed(
    () => this.catalogue()?.paymentSimulationEnabled ?? this.paymentSimulationEnabled(),
  );

  readonly offer = computed<CheckoutOffer | null>(() => {
    if (this.mode() === 'subscribe') {
      const plan = this.plan();
      return plan ? subscribeOffer(plan, todayIso()) : null;
    }
    const current = this.currentPlan();
    const plan = this.catalogue()?.plans.find((candidate) => candidate.isCurrent);
    return current && plan ? renewOffer(current, plan) : null;
  });

  readonly descriptionKey = computed(() => `${this.keys()}.description`);

  /**
   * Avertissement sans blocage : si une formule plafonnée compte moins d'annonces que le compte n'en a en ligne.
   * Pour Premium illimité (`listingLimit === null`), vaut toujours `null`.
   */
  readonly overLimitParams = computed(() => {
    const plan = this.mode() === 'subscribe' ? this.plan() : null;
    const count = this.publishedListingsCount();
    return plan &&
      plan.listingLimit !== null &&
      listingQuotaState(count, plan.listingLimit) === 'over'
      ? { count, limit: plan.listingLimit, plan: plan.name }
      : null;
  });

  /** Dates confirmées par le serveur pour le message de succès. */
  readonly successParams = computed(() => {
    const subscription = this.result()?.subscription;
    const language = this.translate.currentLang();
    return {
      plan: subscription?.planName ?? '',
      start: subscription?.startDate ? formatPlanDate(subscription.startDate, language) : '',
      end: subscription?.endDate ? formatPlanDate(subscription.endDate, language) : '',
    };
  });

  ngOnInit(): void {
    if (this.mode() === 'renew') {
      this.loadCurrentPlan();
    } else if (this.offer() === null) {
      this.fail('conflict', `${CHECKOUT_KEYS}.errors.PLAN_NOT_SUBSCRIBABLE`);
    }
  }

  /** Action principale du récapitulatif : ouverture de Stripe Checkout. */
  continueFromSummary(): void {
    if (this.processing() || this.step() !== 'summary') {
      return;
    }
    if (!this.simulationAvailable()) {
      this.submit(false);
      return;
    }
    this.goToPayment();
  }

  goToPayment(): void {
    this.goTo('payment');
  }

  backToSummary(): void {
    if (!this.processing()) {
      this.goTo('summary');
    }
  }

  retryPayment(): void {
    this.goTo('payment');
  }

  onSimulationChange(decline: boolean): void {
    this.simulateDecline.set(decline);
  }

  /** Demande le paiement (simulé) puis l'activation ou la prolongation au serveur. */
  confirmPayment(): void {
    if (this.processing() || this.step() !== 'payment') {
      return;
    }
    this.submit(this.simulationAvailable() && this.simulateDecline());
  }

  close(): void {
    if (this.processing()) {
      return;
    }
    const step = this.step();
    this.closed.emit(step === 'conflict' || step === 'error' ? 'refresh' : 'unchanged');
  }

  private submit(simulateDecline: boolean): void {
    if (!this.offer()) {
      return;
    }

    this.processing.set(true);
    const plan = this.plan();
    const request$ =
      this.mode() === 'subscribe' && plan
        ? this.api.subscribe(plan.id, simulateDecline)
        : this.api.renew(simulateDecline);

    request$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (updated) => {
        if ('checkoutUrl' in updated) {
          const url = URL.parse(updated.checkoutUrl);
          if (
            !url ||
            url.origin !== 'https://checkout.stripe.com' ||
            url.username ||
            url.password
          ) {
            this.processing.set(false);
            this.fail('error', `${CHECKOUT_KEYS}.errors.failed`);
            return;
          }
          window.location.assign(url.href);
          return;
        }
        this.onSuccess(updated);
      },
      error: (error: unknown) => {
        this.processing.set(false);
        const failure = checkoutFailure(error);
        this.fail(failure.kind, failure.key);
      },
    });
  }

  private loadCurrentPlan(): void {
    this.step.set('loading');
    this.api
      .getPlans()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (catalogue) => {
          this.catalogue.set(catalogue);
          if (this.offer()) {
            this.goTo('summary');
          } else {
            this.fail('conflict', `${CHECKOUT_KEYS}.errors.PLAN_NOT_SUBSCRIBABLE`);
          }
        },
        error: (error: unknown) => this.fail('error', checkoutFailure(error).key),
      });
  }

  private onSuccess(updated: AgencySubscription): void {
    this.processing.set(false);
    this.result.set(updated);
    this.completed.emit(updated);
    this.goTo('success');
  }

  private fail(kind: 'declined' | 'conflict' | 'error', key: string): void {
    this.failureKey.set(key);
    this.goTo(kind);
  }

  /** Change d'étape et place le focus sur l'action principale de la nouvelle étape (le bouton précédent disparaît). */
  private goTo(step: CheckoutStep): void {
    this.step.set(step);
    afterNextRender(() => this.primaryAction()?.nativeElement.focus(), { injector: this.injector });
  }
}

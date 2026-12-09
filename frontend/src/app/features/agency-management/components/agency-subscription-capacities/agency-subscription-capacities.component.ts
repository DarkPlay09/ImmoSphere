import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

import { pluralKey } from '../../../../shared/avis/utils/avis-format';
import { AgencySubscription } from '../../models/agency-subscription.model';
import {
  SUBSCRIPTION_KEYS,
  listingQuotaState,
  usagePercent,
} from '../../pages/agency-subscription/agency-subscription-view';

/** Capacités de l'agence (maquette 336:6461) : annonces publiées par rapport à la limite et agents rattachés. */
@Component({
  selector: 'app-agency-subscription-capacities',
  standalone: true,
  imports: [TranslatePipe],
  templateUrl: './agency-subscription-capacities.component.html',
  styleUrl: './agency-subscription-capacities.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencySubscriptionCapacitiesComponent {
  readonly subscription = input.required<AgencySubscription>();
  /** Affiche la carte « Équipe » uniquement pour une agence (masquée pour un particulier). */
  readonly showTeamCard = input(true);

  readonly isUnlimited = computed(() => this.subscription().listingLimit === null);
  readonly aiImageEditingIncluded = computed(
    () => this.subscription().features?.aiImageEditing ?? this.subscription().subscription?.status === 'ACTIVE',
  );
  readonly usagePercent = computed(() => usagePercent(this.subscription()));
  readonly quotaState = computed(() =>
    listingQuotaState(this.subscription().publishedListingsCount, this.subscription().listingLimit),
  );
  /** Message de limite atteinte ou dépassée ; `null` tant qu'une annonce de plus peut être publiée. */
  readonly quotaMessageKey = computed(() => {
    const state = this.quotaState();
    return state === 'ok' ? null : `${SUBSCRIPTION_KEYS}.listings.${state}`;
  });
  /** La barre ne peut pas annoncer plus que son maximum : le dépassement est dit dans le message. */
  readonly progressValue = computed(() => {
    const limit = this.subscription().listingLimit;
    return limit === null ? 0 : Math.min(this.subscription().publishedListingsCount, limit);
  });
  readonly listingsKey = computed(() =>
    pluralKey(`${SUBSCRIPTION_KEYS}.listings.value`, this.subscription().publishedListingsCount),
  );
  readonly agentsKey = computed(() => pluralKey(`${SUBSCRIPTION_KEYS}.team.value`, this.subscription().agentsCount));
}

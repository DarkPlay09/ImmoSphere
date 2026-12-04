import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

import { pluralKey } from '../../../../shared/avis/utils/avis-format';
import { AgencySubscription } from '../../models/agency-subscription.model';
import { SUBSCRIPTION_KEYS, usagePercent } from '../../pages/agency-subscription/agency-subscription-view';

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

  readonly usagePercent = computed(() => usagePercent(this.subscription()));
  readonly listingsKey = computed(() =>
    pluralKey(`${SUBSCRIPTION_KEYS}.listings.value`, this.subscription().publishedListingsCount),
  );
  readonly agentsKey = computed(() => pluralKey(`${SUBSCRIPTION_KEYS}.team.value`, this.subscription().agentsCount));
}

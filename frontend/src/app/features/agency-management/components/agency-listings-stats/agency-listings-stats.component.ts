import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

import { AgencyListingsIndicators } from '../../models/agency-listings.model';

const ICONS = 'icons/agency-listings';

/** Carte d'indicateur : libellé, valeur, icône (taille de la maquette) et variante de couleur. */
interface StatCard {
  id: string;
  labelKey: string;
  value: number;
  icon: { src: string; width: number; height: number };
}

/** Indicateurs de toute l'agence (maquette 336:428) : actives, sous option, brouillons, vendus ce trimestre. */
@Component({
  selector: 'app-agency-listings-stats',
  standalone: true,
  imports: [TranslatePipe],
  templateUrl: './agency-listings-stats.component.html',
  styleUrl: './agency-listings-stats.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyListingsStatsComponent {
  readonly indicators = input.required<AgencyListingsIndicators>();

  readonly cards = computed<StatCard[]>(() => {
    const indicators = this.indicators();
    return [
      card('active', indicators.active, 'stat-active.svg', 18.4194, 16.5),
      card('underOption', indicators.underOption, 'stat-option.svg', 17.4167, 19.25),
      card('drafts', indicators.drafts, 'stat-drafts.svg', 16.5, 14.6667),
      card('soldThisQuarter', indicators.soldThisQuarter, 'stat-sold.svg', 20.1667, 19.25),
    ];
  });
}

function card(id: string, value: number, icon: string, width: number, height: number): StatCard {
  return {
    id,
    labelKey: `agencyManagement.listings.stats.${id}`,
    value,
    icon: { src: `${ICONS}/${icon}`, width, height },
  };
}

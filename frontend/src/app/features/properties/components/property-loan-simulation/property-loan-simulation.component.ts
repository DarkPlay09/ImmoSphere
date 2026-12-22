import { ChangeDetectionStrategy, Component, computed, input, signal } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

import { BienDetailResponseDto } from '../../data-access/property-detail-response.model';

import {
  MortgageSimulatorComponent,
  MortgagePropertySummary,
} from '../../../../shared/mortgage/components/mortgage-simulator/mortgage-simulator.component';

@Component({
  selector: 'app-property-loan-simulation',
  standalone: true,
  imports: [TranslatePipe, MortgageSimulatorComponent],
  templateUrl: './property-loan-simulation.component.html',
  styleUrl: './property-loan-simulation.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PropertyLoanSimulationComponent {
  // ==========================================
  // DONNÉES DU BIEN
  // ==========================================

  readonly property = input.required<BienDetailResponseDto>();

  readonly drawerOpen = signal(false);

  // ==========================================
  // CONDITIONS D'ACCÈS AU SIMULATEUR
  // ==========================================

  readonly canSimulate = computed(() => {
    const property = this.property();

    return (
      property.typeTransaction.trim().toLowerCase() === 'vente' &&
      property.etatCommercial !== 'Vendu' &&
      Number.isFinite(property.prix) &&
      property.prix > 0
    );
  });

  // ==========================================
  // MAPPING DES DONNÉES IMMOBILIÈRES
  // ==========================================

  readonly mortgageProperty = computed<MortgagePropertySummary>(() => {
    const property = this.property();

    const mainImage = [...property.images]
      .sort((first, second) => first.ordre - second.ordre)
      .find((image) => image.url?.trim());

    return {
      title: property.titre,
      price: property.prix,
      location: `${property.codePostal} ${property.localite}`.trim(),
      imageUrl: mainImage?.url,
    };
  });

  // ==========================================
  // GESTION DU DRAWER
  // ==========================================

  openSimulator(): void {
    if (this.canSimulate()) {
      this.drawerOpen.set(true);
    }
  }

  closeSimulator(): void {
    this.drawerOpen.set(false);
  }
}

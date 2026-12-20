import { ChangeDetectionStrategy, Component, computed, effect, input, output, signal } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { ModalComponent } from '../../../../shared/ui/modal/modal.component';
import { AgencyListing, AgencyListingsOption } from '../../models/agency-listings.model';
import { agentFullName } from '../../pages/agency-listings/agency-listings-view';

/**
 * Fenêtre de changement d'agent responsable d'une annonce (KAN-437), réservée au gestionnaire.
 * Liste uniquement les agents actifs de l'agence.
 */
@Component({
  selector: 'app-agency-reassign-agent-dialog',
  standalone: true,
  imports: [TranslatePipe, AlertComponent, ModalComponent],
  templateUrl: './agency-reassign-agent-dialog.component.html',
  styleUrl: './agency-reassign-agent-dialog.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyReassignAgentDialogComponent {
  readonly listing = input<AgencyListing | null>(null);
  readonly activeAgents = input<AgencyListingsOption[]>([]);
  readonly submitting = input(false);
  readonly errorKey = input<string | null>(null);

  readonly confirmed = output<{ listing: AgencyListing; agentId: number }>();
  readonly cancelled = output<void>();

  readonly selectedAgentId = signal<number | null>(null);

  readonly currentAgentName = computed(() => {
    const current = this.listing();
    return current ? agentFullName(current.agent) : '';
  });

  readonly canSubmit = computed(() => {
    const current = this.listing();
    const target = this.selectedAgentId();
    return !this.submitting() && current !== null && target !== null && target !== current.agent.id;
  });

  constructor() {
    effect(() => {
      const current = this.listing();
      if (!current) {
        this.selectedAgentId.set(null);
        return;
      }
      const agents = this.activeAgents();
      const exists = agents.some((agent) => agent.id === current.agent.id);
      this.selectedAgentId.set(exists ? current.agent.id : (agents[0]?.id ?? null));
    });
  }

  onAgentChange(event: Event): void {
    const value = Number((event.target as HTMLSelectElement).value);
    this.selectedAgentId.set(Number.isInteger(value) && value > 0 ? value : null);
  }

  submit(): void {
    const current = this.listing();
    const agentId = this.selectedAgentId();
    if (current && agentId !== null && this.canSubmit()) {
      this.confirmed.emit({ listing: current, agentId });
    }
  }
}

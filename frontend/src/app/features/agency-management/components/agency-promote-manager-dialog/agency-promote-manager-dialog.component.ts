import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';

import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { ConfirmDialogComponent } from '../../../../shared/ui/confirm-dialog/confirm-dialog.component';
import { AgencyTeamMembershipService } from '../../data-access/agency-team-membership.service';
import { AgencyTeamMember } from '../../models/agency-team.model';
import { memberFullName } from '../../pages/agency-team/agency-team-view';
import { PromoteFailure, promoteFailure } from './agency-promote-manager-view';

/**
 * Confirmation de « Définir comme gestionnaire » (US 27.3). Aucun cadre Figma : même fenêtre que la confirmation
 * du retrait (UC27), en variante neutre puisque rien n'est supprimé. Annuler ne change rien ;
 * confirmer appelle l'API, et un échec réseau ou serveur peut être réessayé sans fermer la fenêtre.
 */
@Component({
  selector: 'app-agency-promote-manager-dialog',
  standalone: true,
  imports: [AlertComponent, ConfirmDialogComponent],
  templateUrl: './agency-promote-manager-dialog.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyPromoteManagerDialogComponent {
  private readonly api = inject(AgencyTeamMembershipService);
  private readonly destroyRef = inject(DestroyRef);

  /** Agent à promouvoir ; la fenêtre est ouverte tant qu'il est défini. */
  readonly member = input<AgencyTeamMember | null>(null);
  readonly agencyName = input('');

  readonly promoted = output<AgencyTeamMember>();
  /** L'équipe a changé entre-temps (agent parti ou déjà gestionnaire) : la liste doit être rechargée. */
  readonly outdated = output<void>();
  readonly cancelled = output<void>();

  readonly promoting = signal(false);
  readonly failure = signal<PromoteFailure | null>(null);

  readonly descriptionParams = computed(() => {
    const member = this.member();
    return { name: member ? memberFullName(member) : '', agency: this.agencyName() };
  });
  readonly confirmLabelKey = computed(() =>
    this.failure()?.retryable ? 'agencyManagement.promoteManager.retry' : 'agencyManagement.promoteManager.confirm',
  );
  readonly confirmDisabled = computed(() => this.failure()?.retryable === false);

  confirm(): void {
    const member = this.member();
    if (member === null) {
      return;
    }

    this.promoting.set(true);
    this.failure.set(null);
    this.api
      .promoteToManager(member.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (updated) => {
          this.promoting.set(false);
          this.promoted.emit(updated);
        },
        error: (error: unknown) => {
          const failure = promoteFailure(error);
          this.promoting.set(false);
          this.failure.set(failure);
          if (!failure.retryable) {
            this.outdated.emit();
          }
        },
      });
  }

  cancel(): void {
    this.failure.set(null);
    this.cancelled.emit();
  }
}

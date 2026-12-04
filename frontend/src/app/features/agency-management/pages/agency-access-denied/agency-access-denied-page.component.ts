import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { map } from 'rxjs';

import type { AgencyAccessDeniedReason } from '../../guards/agency-manager.guard';

const REASONS: readonly AgencyAccessDeniedReason[] = ['forbidden', 'no-agency', 'error'];

/** Refus clair quand un utilisateur connecté n'est pas agent gestionnaire (ou n'a pas d'agence). */
@Component({
  selector: 'app-agency-access-denied-page',
  standalone: true,
  imports: [RouterLink, TranslatePipe],
  template: `
    <section class="access-denied" role="alert">
      <h1>{{ 'agencyManagement.accessDenied.title' | translate }}</h1>
      <p>{{ 'agencyManagement.accessDenied.' + reason() | translate }}</p>
      <a class="access-denied__home" routerLink="/">{{ 'management.sidebar.backToPublic' | translate }}</a>
    </section>
  `,
  styleUrl: './agency-access-denied-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyAccessDeniedPageComponent {
  private readonly queryReason = toSignal(
    inject(ActivatedRoute).queryParamMap.pipe(map((params) => params.get('reason'))),
  );

  readonly reason = computed<AgencyAccessDeniedReason>(() => {
    const reason = this.queryReason() as AgencyAccessDeniedReason;
    return REASONS.includes(reason) ? reason : 'forbidden';
  });
}

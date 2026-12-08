import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { map } from 'rxjs';

import type { AgencyAccessDeniedReason } from '../../guards/agency-access-refusal';

const REASONS: readonly AgencyAccessDeniedReason[] = ['forbidden', 'no-agency', 'error'];

/** Refus clair quand un utilisateur connecté n'est pas agent gestionnaire (ou n'a pas d'agence). */
@Component({
  selector: 'app-agency-access-denied-page',
  standalone: true,
  imports: [RouterLink, TranslatePipe],
  template: `
    <section class="access-denied" role="alert" aria-labelledby="access-denied-title">
      <span class="access-denied__icon" aria-hidden="true"></span>
      <h1 class="access-denied__title" id="access-denied-title">
        {{ 'agencyManagement.accessDenied.title' | translate }}
      </h1>
      <p class="access-denied__message">{{ 'agencyManagement.accessDenied.' + reason() | translate }}</p>
      <a class="access-denied__home" routerLink="/">
        <span class="access-denied__home-icon" aria-hidden="true"></span>
        {{ 'management.sidebar.backToPublic' | translate }}
      </a>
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

import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { map } from 'rxjs';

import type { AdminAccessDeniedReason } from '../../guards/admin.guard';

const REASONS: readonly AdminAccessDeniedReason[] = ['forbidden', 'error'];

/** Page de refus d'accès lorsqu'un utilisateur connecté sans droits administrateur ouvre `/admin`. */
@Component({
  selector: 'app-admin-access-denied-page',
  standalone: true,
  imports: [RouterLink, TranslatePipe],
  template: `
    <section class="access-denied" role="alert" aria-labelledby="admin-access-denied-title">
      <span class="access-denied__icon" aria-hidden="true"></span>
      <h1 class="access-denied__title" id="admin-access-denied-title">
        {{ 'admin.accessDenied.title' | translate }}
      </h1>
      <p class="access-denied__message">{{ 'admin.accessDenied.' + reason() | translate }}</p>
      <a class="access-denied__home" routerLink="/">
        <span class="access-denied__home-icon" aria-hidden="true"></span>
        {{ 'management.sidebar.backToPublic' | translate }}
      </a>
    </section>
  `,
  styleUrl: './admin-access-denied-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminAccessDeniedPageComponent {
  private readonly queryReason = toSignal(
    inject(ActivatedRoute).queryParamMap.pipe(map((params) => params.get('reason'))),
  );

  readonly reason = computed<AdminAccessDeniedReason>(() => {
    const reason = this.queryReason() as AdminAccessDeniedReason;
    return REASONS.includes(reason) ? reason : 'forbidden';
  });
}

import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';

import { toSignal } from '@angular/core/rxjs-interop';

import { ActivatedRoute, RouterLink } from '@angular/router';

import { TranslatePipe } from '@ngx-translate/core';

import { map } from 'rxjs';

import type { NotaryAccessDeniedReason } from '../../guards/notary-management.guard';

const REASONS: readonly NotaryAccessDeniedReason[] = ['forbidden', 'unavailable', 'error'];

@Component({
  selector: 'app-notary-access-denied-page',

  standalone: true,

  imports: [RouterLink, TranslatePipe],

  templateUrl: './notary-access-denied-page.component.html',
  styleUrl: './notary-access-denied-page.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotaryAccessDeniedPageComponent {
  private readonly route = inject(ActivatedRoute);

  // ==========================================
  // RAISON DU REFUS
  // ==========================================

  private readonly queryReason = toSignal(
    this.route.queryParamMap.pipe(map((params) => params.get('reason'))),
  );

  readonly reason = computed<NotaryAccessDeniedReason>(() => {
    const reason = this.queryReason() as NotaryAccessDeniedReason;

    return REASONS.includes(reason) ? reason : 'forbidden';
  });

  // ==========================================
  // POSSIBILITÉ DE RÉESSAYER
  // ==========================================

  readonly canRetry = computed(() => this.reason() === 'error');
}

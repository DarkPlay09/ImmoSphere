import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { map } from 'rxjs';

import { EmptyStateComponent } from '../../../../shared/ui/empty-state/empty-state.component';

/** Page provisoire accessible pour les sections d'administration livrées dans les lots D et E. */
@Component({
  selector: 'app-admin-placeholder-page',
  standalone: true,
  imports: [RouterLink, TranslatePipe, EmptyStateComponent],
  template: `
    <div class="admin-placeholder">
      <header class="admin-placeholder__header">
        <h1>{{ titleKey() | translate }}</h1>
        <p>{{ descriptionKey() | translate }}</p>
      </header>

      <section class="admin-placeholder__card" aria-live="polite">
        <app-empty-state
          titleKey="admin.comingSoon.title"
          descriptionKey="admin.comingSoon.description"
          [compact]="false"
        />
        <a class="admin-placeholder__back" routerLink="/admin">
          {{ 'admin.comingSoon.backToDashboard' | translate }}
        </a>
      </section>
    </div>
  `,
  styleUrl: './admin-placeholder-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminPlaceholderPageComponent {
  private readonly data = toSignal(
    inject(ActivatedRoute).data.pipe(map((d) => d as { titleKey?: string; descriptionKey?: string })),
  );

  readonly titleKey = computed(() => this.data()?.titleKey ?? 'admin.comingSoon.title');
  readonly descriptionKey = computed(
    () => this.data()?.descriptionKey ?? 'admin.comingSoon.description',
  );
}

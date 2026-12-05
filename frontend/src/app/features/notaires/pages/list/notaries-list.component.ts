import { ChangeDetectionStrategy, Component, computed, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

import { NotaryDirectoryCardComponent } from '../../components/notary-directory-card/notary-directory-card.component';

import { PaginationComponent } from '../../../../shared/ui/pagination/pagination.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';
import { EmptyStateComponent } from '../../../../shared/ui/empty-state/empty-state.component';
import { AlertComponent } from '../../../../shared/ui/alert/alert.component';

import { INITIAL_NOTARY_DIRECTORY_STATE } from '../../models/notary-directory.model';

import type { NotaryDirectoryState } from '../../models/notary-directory.model';

@Component({
  selector: 'app-notaries-list',
  standalone: true,
  imports: [
    TranslatePipe,
    RouterLink,
    NotaryDirectoryCardComponent,
    PaginationComponent,
    LoadingStateComponent,
    EmptyStateComponent,
    AlertComponent,
  ],
  templateUrl: './notaries-list.component.html',
  styleUrl: './notaries-list.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotariesListComponent {
  readonly state = signal<NotaryDirectoryState>(INITIAL_NOTARY_DIRECTORY_STATE);

  readonly notaries = computed(() => this.state().items);

  readonly totalItems = computed(() => this.state().totalItems);

  readonly loading = computed(() => this.state().status === 'loading');

  readonly loaded = computed(() => this.state().status === 'success');

  readonly hasError = computed(() => this.state().status === 'error');
}

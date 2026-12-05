import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { TranslatePipe } from '@ngx-translate/core';
import { finalize } from 'rxjs';

import { ActionButtonComponent } from '../../../../shared/ui/action-button/action-button.component';
import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { SectionCardComponent } from '../../../../shared/ui/section-card/section-card.component';
import { NotaryProfileApiService, type NotaryVerificationRequest } from '../../data-access/notary-profile-api.service';

type Checks = { directory: boolean; identity: boolean };

@Component({
  selector: 'app-notary-verification',
  standalone: true,
  imports: [TranslatePipe, ActionButtonComponent, AlertComponent, SectionCardComponent],
  templateUrl: './notary-verification.component.html',
  styleUrl: './notary-verification.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotaryVerificationComponent {
  private readonly api = inject(NotaryProfileApiService);
  private readonly destroyRef = inject(DestroyRef);
  readonly requests = signal<NotaryVerificationRequest[]>([]);
  readonly checks = signal<Record<string, Checks>>({});
  readonly loading = signal(false);
  readonly busy = signal(false);
  readonly error = signal(false);

  constructor() { this.refresh(); }

  refresh(): void {
    if (this.loading() || this.busy()) return;
    this.error.set(false);
    this.loading.set(true);
    this.checks.set({});
    this.api.getVerificationRequests().pipe(takeUntilDestroyed(this.destroyRef),
      finalize(() => this.loading.set(false))).subscribe({
      next: rows => this.requests.set(rows),
      error: () => { this.requests.set([]); this.error.set(true); },
    });
  }

  setCheck(id: string, key: keyof Checks, value: boolean): void {
    this.checks.update(all => ({ ...all, [id]: { ...(all[id] ?? { directory: false, identity: false }), [key]: value } }));
  }

  decide(request: NotaryVerificationRequest, approved: boolean): void {
    const check = this.checks()[request.requestId];
    if (this.busy() || this.loading() || (approved && (!check?.directory || !check?.identity))) return;
    this.error.set(false);
    this.busy.set(true);
    this.api.decide(request, approved, !!check?.directory, !!check?.identity)
      .pipe(takeUntilDestroyed(this.destroyRef), finalize(() => this.busy.set(false)))
      .subscribe({
        next: () => this.requests.update(rows => rows.filter(row => row.requestId !== request.requestId)),
        error: () => { this.error.set(true); this.checks.set({}); },
      });
  }
}

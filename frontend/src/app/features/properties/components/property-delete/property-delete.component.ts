import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { TranslatePipe } from '@ngx-translate/core';
import { finalize } from 'rxjs';

import { ActionButtonComponent } from '../../../../shared/ui/action-button/action-button.component';
import { ModalComponent } from '../../../../shared/ui/modal/modal.component';
import { PropertyCommercialStatusApiService } from '../../data-access/property-commercial-status-api.service';

@Component({
  selector: 'app-property-delete',
  imports: [ActionButtonComponent, ModalComponent, TranslatePipe],
  templateUrl: './property-delete.component.html',
  styleUrl: './property-delete.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PropertyDeleteComponent {
  private readonly api = inject(PropertyCommercialStatusApiService);
  private readonly destroyRef = inject(DestroyRef);

  readonly propertyId = input.required<number>();
  readonly title = input<string | null | undefined>();
  readonly locality = input<string | null | undefined>();
  readonly draft = input.required<boolean>();
  readonly triggerKey = input('propertyDeletion.action');
  readonly compact = input(false);
  readonly expandCompactOnMobile = input(false);
  readonly disabled = input(false);
  readonly deleted = output<void>();

  readonly open = signal(false);
  readonly pending = signal(false);
  readonly errorKey = signal<string | null>(null);
  readonly copy = computed(() => this.draft() ? 'propertyDeletion.draft' : 'propertyDeletion.listing');

  show(): void {
    this.errorKey.set(null);
    this.open.set(true);
  }

  cancel(): void {
    if (!this.pending()) this.open.set(false);
  }

  confirm(): void {
    if (!this.open() || this.pending()) return;

    this.pending.set(true);
    this.errorKey.set(null);
    this.api.deleteProperty(this.propertyId(), this.draft()).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.pending.set(false)),
    ).subscribe({
      next: () => {
        this.open.set(false);
        this.deleted.emit();
      },
      error: (error: HttpErrorResponse) => {
        this.errorKey.set(error.error?.code === 'bien_avec_vente'
          ? 'propertyDeletion.errors.sale'
          : 'propertyDeletion.errors.generic');
      },
    });
  }
}

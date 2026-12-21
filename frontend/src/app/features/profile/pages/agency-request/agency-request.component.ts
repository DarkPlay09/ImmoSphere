import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  HostListener,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { finalize } from 'rxjs';

import { ManagementPageHeaderComponent } from '../../../../layout/management/management-page-header/management-page-header.component';
import { ActionButtonComponent } from '../../../../shared/ui/action-button/action-button.component';
import { SectionCardComponent } from '../../../../shared/ui/section-card/section-card.component';
import { AuthSessionService } from '../../../auth/data-access/auth-session.service';
import {
  AgencyRequestService,
  AgencyRequestStatus,
} from '../../data-access/agency-request.service';

export function validBce(control: AbstractControl) {
  const digits = control.value.trim().replace(/[. ]/g, '').replace(/^BE/i, '');
  return /^[01]\d{9}$/.test(digits) &&
    97 - (Number(digits.slice(0, 8)) % 97) === Number(digits.slice(8))
    ? null
    : { bce: true };
}

@Component({
  selector: 'app-agency-request',
  standalone: true,
  imports: [
    DatePipe,
    RouterLink,
    ReactiveFormsModule,
    TranslatePipe,
    SectionCardComponent,
    ActionButtonComponent,
    ManagementPageHeaderComponent,
  ],
  templateUrl: './agency-request.component.html',
  styleUrl: './agency-request.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyRequestComponent {
  private readonly api = inject(AgencyRequestService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly translate = inject(TranslateService);
  readonly user = inject(AuthSessionService).user;
  readonly status = signal<AgencyRequestStatus | null>(null);
  readonly saving = signal(false);
  readonly error = signal('');
  readonly files = signal<File[]>([]);
  readonly fileError = signal(false);
  readonly attempted = signal(false);

  readonly sections = [
    { title: 'agency', fields: ['name', 'bce', 'email', 'phone'] },
    { title: 'address', fields: ['street', 'number', 'postalCode', 'city'] },
  ] as const;

  readonly form = inject(FormBuilder).nonNullable.group({
    name: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(200)]],
    bce: [
      this.user()?.enterpriseNumber ?? '',
      [Validators.required, Validators.maxLength(20), validBce],
    ],
    phone: [
      this.user()?.phoneNumber ?? '',
      [
        Validators.required,
        Validators.maxLength(30),
        Validators.pattern(/^\+?\d(?:[ .()/\-]*\d){7,14}$/),
      ],
    ],
    email: [
      this.user()?.email ?? '',
      [Validators.required, Validators.email, Validators.pattern(/^[^\s@]+@[^\s@]+\.[^\s@]+$/)],
    ],
    street: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(150)]],
    number: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(20)]],
    postalCode: ['', [Validators.required, Validators.pattern(/^[1-9]\d{3}$/)]],
    city: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(150)]],
    accepted: [false, Validators.requiredTrue],
  });

  constructor() {
    this.load();
  }

  load() {
    this.error.set('');
    this.api
      .getStatus()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (status) => this.status.set(status),
        error: (e: HttpErrorResponse) => this.error.set(e.status === 403 ? 'restricted' : 'failed'),
      });
  }

  select(input: HTMLInputElement, index?: number) {
    const added = Array.from(input.files ?? []);
    input.value = '';
    if (!added.length) return;
    const updated = [...this.files()];
    updated.splice(index ?? updated.length, index == null ? 0 : 1, ...added);
    if (
      updated.length > 3 ||
      added.some(
        (f) =>
          !/\.(pdf|png|jpe?g)$/i.test(f.name) ||
          f.name.length > 255 ||
          !f.size ||
          f.size > 5 * 1024 * 1024,
      )
    ) {
      this.fileError.set(true);
      return;
    }
    this.files.set(updated);
    this.fileError.set(false);
    this.form.markAsDirty();
  }

  remove(index: number) {
    this.files.update((files) => files.filter((_, i) => i !== index));
    this.fileError.set(false);
  }

  submit() {
    if (this.saving()) return;
    this.attempted.set(true);
    this.form.markAllAsTouched();
    this.error.set('');
    if (this.form.invalid || !this.files().length) return;

    const data = new FormData();
    for (const [key, value] of Object.entries(this.form.getRawValue())) {
      data.append(key, String(value).trim());
    }
    this.files().forEach((file) => data.append('proofs', file));
    this.saving.set(true);
    this.api
      .submit(data)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.saving.set(false)),
      )
      .subscribe({
        next: (status) => this.finish(status),
        error: (e: HttpErrorResponse) => {
          if (e.status === 409 && e.error?.duplicateBce) this.error.set('duplicate');
          else if (e.status === 409 && (e.error?.agency || e.error?.reference))
            this.finish(e.error);
          else if (e.status === 413 || e.error?.field === 'proofs') this.fileError.set(true);
          else this.error.set(e.status === 403 ? 'restricted' : 'failed');
        },
      });
  }

  private finish(status: AgencyRequestStatus) {
    this.form.markAsPristine();
    this.files.set([]);
    this.status.set(status);
  }

  canLeave() {
    return (
      !this.saving() &&
      (!this.form.dirty || window.confirm(this.translate.instant('agencyRequest.leave')))
    );
  }

  @HostListener('window:beforeunload', ['$event'])
  beforeUnload(event: BeforeUnloadEvent) {
    if (this.form.dirty) event.preventDefault();
  }
}

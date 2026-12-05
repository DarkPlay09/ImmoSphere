import { ChangeDetectionStrategy, Component, DestroyRef, effect, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { finalize, forkJoin } from 'rxjs';

import type { AuthenticatedUser } from '../../../auth/data-access/auth-session.service';
import { ActionButtonComponent } from '../../../../shared/ui/action-button/action-button.component';
import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { SectionCardComponent } from '../../../../shared/ui/section-card/section-card.component';
import { NotaryProfileApiService, type NotaryProfileState, type NotaryProvince } from '../../data-access/notary-profile-api.service';

@Component({
  selector: 'app-notary-profile',
  standalone: true,
  imports: [ReactiveFormsModule, TranslatePipe, ActionButtonComponent, AlertComponent, SectionCardComponent],
  templateUrl: './notary-profile.component.html',
  styleUrl: './notary-profile.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotaryProfileComponent {
  private readonly api = inject(NotaryProfileApiService);
  private readonly destroyRef = inject(DestroyRef);
  readonly user = input.required<AuthenticatedUser>();
  readonly provinces = signal<NotaryProvince[]>([]);
  readonly state = signal<NotaryProfileState | null>(null);
  readonly loading = signal(true);
  readonly ready = signal(false);
  readonly busy = signal(false);
  readonly feedback = signal<string | null>(null);
  readonly error = signal<string | null>(null);
  readonly languages = ['fr', 'nl', 'de', 'en'] as const;
  readonly form = new FormGroup({
    street: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(150)] }),
    number: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(20)] }),
    box: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(20)] }),
    postalCode: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.pattern(/^[0-9]{4}$/)] }),
    city: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(100)] }),
    provinceId: new FormControl(0, { nonNullable: true, validators: [Validators.min(1)] }),
    description: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(2000)] }),
    languages: new FormControl<string[]>([], { nonNullable: true, validators: [Validators.required] }),
  });

  constructor() {
    // Recharger le statut après une modification des données personnelles.
    effect((onCleanup) => {
      this.user();
      this.loading.set(true);
      this.ready.set(false);
      this.error.set(null);
      const subscription = forkJoin({ profile: this.api.getProfile(), provinces: this.api.getProvinces() })
        .pipe(finalize(() => this.loading.set(false)))
        .subscribe({
          next: ({ profile, provinces }) => {
            this.provinces.set(provinces);
            this.fill(profile);
            this.ready.set(true);
          },
          error: () => this.error.set('profile.notary.error'),
        });
      onCleanup(() => subscription.unsubscribe());
    });
  }

  private fill(state: NotaryProfileState | null): void {
    this.state.set(state);
    const p = state?.profile;
    this.form.reset({ street: p?.street ?? '', number: p?.number ?? '', box: p?.box ?? '',
      postalCode: p?.postalCode ?? '', city: p?.city ?? '', provinceId: p?.provinceId ?? 0,
      description: p?.description ?? '', languages: p?.languages ?? [] });
  }

  toggleLanguage(code: string, checked: boolean): void {
    const control = this.form.controls.languages;
    control.setValue(checked ? [...new Set([...control.value, code])] : control.value.filter(l => l !== code));
    control.markAsDirty();
  }

  save(): void {
    if (this.busy() || !this.ready()) return;
    const raw = this.form.getRawValue();
    const profile = { ...raw, street: raw.street.trim(), number: raw.number.trim(),
      box: raw.box.trim(), postalCode: raw.postalCode.trim(), city: raw.city.trim(), description: raw.description.trim() };
    this.form.setValue(profile);
    this.form.markAllAsTouched();
    this.error.set(null);
    this.feedback.set(null);
    if (this.form.invalid) {
      this.error.set('profile.notary.invalid');
      return;
    }
    this.busy.set(true);
    this.form.disable();
    this.api.saveProfile({ ...profile, box: profile.box || null, description: profile.description || null })
      .pipe(takeUntilDestroyed(this.destroyRef), finalize(() => { this.busy.set(false); this.form.enable(); }))
      .subscribe({ next: state => { this.fill(state); this.feedback.set('profile.notary.saved'); },
        error: () => this.error.set('profile.notary.error') });
  }

}

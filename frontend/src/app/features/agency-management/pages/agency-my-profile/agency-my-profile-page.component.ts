import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormGroup, ReactiveFormsModule } from '@angular/forms';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { finalize, map } from 'rxjs';

import { LANGUAGES } from '../../../../core/i18n/languages.data';
import type { LanguageCode } from '../../../../core/i18n/language.model';
import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { AgencyProfileBannerComponent } from '../../components/agency-profile-banner/agency-profile-banner.component';
import { AgencyProfilePersonalSectionComponent } from '../../components/agency-profile-personal-section/agency-profile-personal-section.component';
import { AgencyProfileSaveBarComponent } from '../../components/agency-profile-save-bar/agency-profile-save-bar.component';
import { AgencyProfileSecuritySectionComponent } from '../../components/agency-profile-security-section/agency-profile-security-section.component';
import { AgencyMemberStore } from '../../data-access/agency-member.store';
import {
  EMPTY_PASSWORD,
  PasswordServerError,
  PersonalValue,
  createPasswordForm,
  createPersonalForm,
  hasPasswordInput,
  passwordServerError,
  personalValueOf,
  sameIdentity,
  samePersonalValue,
  saveErrorKey,
  trimPersonalValue,
} from './agency-my-profile-form';
import { AgencyMyProfileSaver, SavedPart } from './agency-my-profile.saver';

const KEYS = 'agencyManagement.myProfile';

/**
 * « Mon profil » de l'espace agence (UC26, US 26.10, maquette 336:6774), ouverte à tout agent d'une agence.
 * L'agent est déjà chargé par `agencyMemberGuard`. La barre d'enregistrement n'apparaît qu'en cas de
 * modification ; « Annuler » remet les valeurs enregistrées.
 */
@Component({
  selector: 'app-agency-my-profile-page',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    TranslatePipe,
    AlertComponent,
    AgencyProfileBannerComponent,
    AgencyProfilePersonalSectionComponent,
    AgencyProfileSecuritySectionComponent,
    AgencyProfileSaveBarComponent,
  ],
  providers: [AgencyMyProfileSaver],
  templateUrl: './agency-my-profile-page.component.html',
  styleUrl: './agency-my-profile-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyMyProfilePageComponent {
  private readonly saver = inject(AgencyMyProfileSaver);
  private readonly translate = inject(TranslateService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly element = inject<ElementRef<HTMLElement>>(ElementRef);

  readonly member = inject(AgencyMemberStore).member;

  readonly personalForm = createPersonalForm();
  readonly passwordForm = createPasswordForm();
  readonly form = new FormGroup({ personal: this.personalForm, password: this.passwordForm });

  /** Valeurs enregistrées, rétablies par « Annuler ». */
  private readonly saved = signal<PersonalValue | null>(null);
  private readonly formValue = toSignal(
    this.form.valueChanges.pipe(map(() => this.form.getRawValue())),
    {
      initialValue: this.form.getRawValue(),
    },
  );

  readonly saving = signal(false);
  readonly savedFeedback = signal(false);
  readonly errorKey = signal<string | null>(null);
  readonly passwordError = signal<PasswordServerError | null>(null);

  readonly hasChanges = computed(() => {
    const saved = this.saved();
    const { personal, password } = this.formValue();
    return (saved !== null && !samePersonalValue(personal, saved)) || hasPasswordInput(password);
  });

  constructor() {
    const member = this.member();
    if (member) {
      this.restore(personalValueOf(member, this.currentLanguage()));
    }
  }

  clearFeedback(): void {
    this.savedFeedback.set(false);
    this.errorKey.set(null);
    this.passwordError.set(null);
  }

  cancel(): void {
    const saved = this.saved();
    if (saved) {
      this.restore(saved);
    }
    this.passwordForm.reset(EMPTY_PASSWORD);
    this.clearFeedback();
  }

  save(): void {
    const saved = this.saved();
    const email = this.member()?.email;
    if (this.saving() || !saved || !email) {
      return;
    }

    this.clearFeedback();
    this.personalForm.setValue(trimPersonalValue(this.personalForm.getRawValue()));
    this.form.markAllAsTouched();
    if (this.form.invalid) {
      this.errorKey.set(`${KEYS}.errors.form`);
      queueMicrotask(() => {
        this.element.nativeElement
          .querySelector<HTMLElement>('[aria-invalid="true"], input.ng-invalid, select.ng-invalid')
          ?.focus();
      });
      return;
    }

    const personal = this.personalForm.getRawValue();
    const password = this.passwordForm.getRawValue();
    this.saving.set(true);
    this.saver
      .save({
        email,
        identity: sameIdentity(personal, saved) ? null : personal,
        language: personal.language === saved.language ? null : personal.language,
        password: hasPasswordInput(password) ? password : null,
      })
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.saving.set(false)),
      )
      .subscribe({
        next: (part) => this.confirm(part, personal),
        complete: () => this.savedFeedback.set(true),
        error: (error: unknown) => this.fail(error),
      });
  }

  /** Une partie confirmée devient la nouvelle référence de « Annuler », même si une étape suivante échoue. */
  private confirm(part: SavedPart, personal: PersonalValue): void {
    if (part === 'password') {
      this.passwordForm.reset(EMPTY_PASSWORD);
      return;
    }
    this.saved.update(
      (saved) =>
        saved &&
        (part === 'identity'
          ? { ...personal, language: saved.language }
          : { ...saved, language: personal.language }),
    );
  }

  private fail(error: unknown): void {
    const passwordError = passwordServerError(error);
    this.passwordError.set(passwordError);
    this.errorKey.set(passwordError ? `${KEYS}.errors.passwordNotChanged` : saveErrorKey(error));
  }

  private restore(value: PersonalValue): void {
    this.saved.set(value);
    this.personalForm.reset(value);
  }

  private currentLanguage(): LanguageCode {
    const current = this.translate.currentLang();
    return LANGUAGES.find(({ code }) => code === current)?.code ?? 'fr';
  }
}

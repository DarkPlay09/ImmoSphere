import { HttpErrorResponse } from '@angular/common/http';
import {
  AbstractControl,
  FormControl,
  FormGroup,
  ValidationErrors,
  Validators,
} from '@angular/forms';

import type { LanguageCode } from '../../../../core/i18n/language.model';
import { passwordRuleStatus } from '../../../../shared/utils/password-rules';
import { PHONE_NUMBER_PATTERN } from '../../../../shared/utils/phone-number';
import type { UpdateProfileRequest } from '../../../auth/data-access/auth-api.service';
import { AgencyMemberProfile } from '../../models/agency-member-profile.model';

const KEYS = 'agencyManagement.myProfile';

/** Informations personnelles : l'e-mail est affiché à part, en lecture seule. */
export interface PersonalValue {
  givenName: string;
  name: string;
  phoneNumber: string;
  enterpriseNumber: string;
  approvalNumber: string;
  language: LanguageCode;
}

export interface PasswordValue {
  currentPassword: string;
  newPassword: string;
  confirmation: string;
}

export type PersonalField = keyof Omit<PersonalValue, 'language'>;
export type PasswordField = keyof PasswordValue;

export type PersonalForm = FormGroup<{ [K in keyof PersonalValue]: FormControl<PersonalValue[K]> }>;
export type PasswordForm = FormGroup<{ [K in PasswordField]: FormControl<string> }>;

export const EMPTY_PASSWORD: PasswordValue = {
  currentPassword: '',
  newPassword: '',
  confirmation: '',
};

function nonBlankValidator(control: AbstractControl): ValidationErrors | null {
  const value = String(control.value ?? '');
  return value.trim().length > 0 ? null : { required: true };
}

export function createPersonalForm(): PersonalForm {
  return new FormGroup({
    givenName: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, nonBlankValidator],
    }),
    name: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, nonBlankValidator],
    }),
    phoneNumber: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, nonBlankValidator, Validators.pattern(PHONE_NUMBER_PATTERN)],
    }),
    enterpriseNumber: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, nonBlankValidator],
    }),
    approvalNumber: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, nonBlankValidator],
    }),
    language: new FormControl<LanguageCode>('fr', {
      nonNullable: true,
      validators: [Validators.required],
    }),
  });
}

/** Les trois champs sont facultatifs ensemble : dès que l'un est rempli, tous doivent l'être (voir `passwordFieldErrorKey`). */
export function createPasswordForm(): PasswordForm {
  return new FormGroup(
    {
      currentPassword: new FormControl('', { nonNullable: true }),
      newPassword: new FormControl('', { nonNullable: true }),
      confirmation: new FormControl('', { nonNullable: true }),
    },
    { validators: passwordChangeValidator },
  );
}

export function personalValueOf(
  member: AgencyMemberProfile,
  language: LanguageCode,
): PersonalValue {
  return {
    givenName: member.givenName,
    name: member.name,
    phoneNumber: member.phoneNumber ?? '',
    enterpriseNumber: member.enterpriseNumber ?? '',
    approvalNumber: member.approvalNumber ?? '',
    language,
  };
}

/** Coordonnées comparées après nettoyage des espaces : retaper la même valeur n'est pas une modification. */
export function sameIdentity(a: PersonalValue, b: PersonalValue): boolean {
  return (['givenName', 'name', 'phoneNumber', 'enterpriseNumber', 'approvalNumber'] as const).every(
    (key) => a[key].trim() === b[key].trim(),
  );
}

export function samePersonalValue(a: PersonalValue, b: PersonalValue): boolean {
  return sameIdentity(a, b) && a.language === b.language;
}

export function hasPasswordInput(value: PasswordValue): boolean {
  return Object.values(value).some((text) => text !== '');
}

export function trimPersonalValue(value: PersonalValue): PersonalValue {
  return {
    ...value,
    givenName: value.givenName.trim(),
    name: value.name.trim(),
    phoneNumber: value.phoneNumber.trim(),
    enterpriseNumber: value.enterpriseNumber.trim(),
    approvalNumber: value.approvalNumber.trim(),
  };
}

/** Requête de l'UC 15 : l'e-mail renvoyé est toujours l'adresse enregistrée (elle n'est pas modifiable ici). */
export function personalRequest(value: PersonalValue, email: string): UpdateProfileRequest {
  return {
    givenName: value.givenName,
    name: value.name,
    email,
    phoneNumber: value.phoneNumber || null,
    enterpriseNumber: value.enterpriseNumber || null,
    approvalNumber: value.approvalNumber || null,
  };
}

/** Message sous un champ des informations personnelles ; `null` s'il est valide. */
export function personalFieldErrorKey(control: AbstractControl): string | null {
  if (control.hasError('required')) {
    return `${KEYS}.errors.required`;
  }
  return control.hasError('pattern') ? `${KEYS}.errors.phone` : null;
}

/** Message sous un champ du changement de mot de passe ; rien tant qu'aucun des trois n'est rempli. */
export function passwordFieldErrorKey(value: PasswordValue, field: PasswordField): string | null {
  if (!hasPasswordInput(value)) {
    return null;
  }
  if (value[field] === '') {
    return `${KEYS}.errors.required`;
  }
  if (
    field === 'newPassword' &&
    Object.values(passwordRuleStatus(value.newPassword)).includes(false)
  ) {
    return `${KEYS}.errors.passwordRules`;
  }
  return field === 'confirmation' && value.confirmation !== value.newPassword
    ? `${KEYS}.errors.passwordMismatch`
    : null;
}

function passwordChangeValidator(group: AbstractControl): ValidationErrors | null {
  const value = group.getRawValue() as PasswordValue;
  const fields = Object.keys(value) as PasswordField[];
  return fields.some((field) => passwordFieldErrorKey(value, field))
    ? { passwordChange: true }
    : null;
}

/** Refus de l'API rattaché à un champ du mot de passe, avec son message. */
export interface PasswordServerError {
  field: PasswordField;
  key: string;
}

export function passwordServerError(error: unknown): PasswordServerError | null {
  const code =
    error instanceof HttpErrorResponse
      ? (error.error as { code?: string } | null)?.code
      : undefined;
  if (code === 'CURRENT_PASSWORD_INCORRECT') {
    return { field: 'currentPassword', key: `${KEYS}.errors.currentPasswordIncorrect` };
  }
  return code === 'PASSWORD_TOO_WEAK'
    ? { field: 'newPassword', key: `${KEYS}.errors.passwordRules` }
    : null;
}

/** Message général d'un échec d'enregistrement ; la saisie est conservée. */
export function saveErrorKey(error: unknown): string {
  const status = error instanceof HttpErrorResponse ? error.status : -1;
  switch (status) {
    case 0:
      return `${KEYS}.errors.network`;
    case 400:
    case 422:
      return `${KEYS}.errors.invalid`;
    case 401:
      return `${KEYS}.errors.session`;
    case 429:
      return `${KEYS}.errors.tooManyAttempts`;
    default:
      return `${KEYS}.errors.server`;
  }
}

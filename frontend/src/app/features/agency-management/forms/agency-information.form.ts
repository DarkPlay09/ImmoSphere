import { AbstractControl, FormControl, FormGroup, Validators } from '@angular/forms';

import { AGENCY_LIMITS, AgencyProfile, AgencyProfileRequest } from '../models/agency-profile.model';

const text = (validators = [Validators.maxLength(AGENCY_LIMITS.textMaxLength)]) =>
  new FormControl('', { nonNullable: true, validators });
const list = () => new FormControl<string[]>([], { nonNullable: true });

/** Même format que l'API : 8 à 15 chiffres après retrait des séparateurs usuels. */
const PHONE_PATTERN = /^\+?(?:[\s().\-/]*\d){8,15}[\s().\-/]*$/;
const WEBSITE_PATTERN = /^https?:\/\/[^\s/]+\.[^\s]+$/i;
const POSTAL_CODE_PATTERN = /^\d{4}$/;

export function createAgencyInformationForm(currentYear: number) {
  return new FormGroup({
    identity: new FormGroup({
      name: text([Validators.required, Validators.maxLength(AGENCY_LIMITS.nameMaxLength)]),
      legalForm: text([]),
      foundedYear: new FormControl<number | null>(null, [
        Validators.min(AGENCY_LIMITS.foundedYearMin),
        Validators.max(currentYear),
      ]),
    }),
    contact: new FormGroup({
      streetAndNumber: text(),
      postalCode: text([Validators.pattern(POSTAL_CODE_PATTERN)]),
      city: text(),
      region: text([]),
      phone: text([Validators.pattern(PHONE_PATTERN)]),
      email: text([Validators.email, Validators.maxLength(AGENCY_LIMITS.textMaxLength)]),
      website: text([Validators.pattern(WEBSITE_PATTERN), Validators.maxLength(AGENCY_LIMITS.textMaxLength)]),
      openingHours: text(),
    }),
    presentation: new FormGroup({
      description: text([Validators.maxLength(AGENCY_LIMITS.descriptionMaxLength)]),
      serviceAreas: list(),
      propertyTypes: list(),
      languages: list(),
      services: list(),
    }),
  });
}

export type AgencyInformationForm = ReturnType<typeof createAgencyInformationForm>;
export type AgencyInformationFormValue = ReturnType<AgencyInformationForm['getRawValue']>;

/** Valeurs du formulaire à partir du profil enregistré (aussi utilisé par « Annuler les modifications »). */
export function toFormValue(profile: AgencyProfile): AgencyInformationFormValue {
  return {
    identity: { name: profile.name, legalForm: profile.legalForm ?? '', foundedYear: profile.foundedYear },
    contact: {
      streetAndNumber: profile.streetAndNumber ?? '',
      postalCode: profile.postalCode ?? '',
      city: profile.city ?? '',
      region: profile.region ?? '',
      phone: profile.phone ?? '',
      email: profile.email ?? '',
      website: profile.website ?? '',
      openingHours: profile.openingHours ?? '',
    },
    presentation: {
      description: profile.description ?? '',
      serviceAreas: [...profile.serviceAreas],
      propertyTypes: [...profile.propertyTypes],
      languages: [...profile.languages],
      services: [...profile.services],
    },
  };
}

/** Requête envoyée à l'API : textes nettoyés, champs vides envoyés à `null`. */
export function toRequest(value: AgencyInformationFormValue): AgencyProfileRequest {
  const { identity, contact, presentation } = value;
  return {
    name: identity.name.trim(),
    legalForm: orNull(identity.legalForm),
    foundedYear: identity.foundedYear ?? null,
    streetAndNumber: orNull(contact.streetAndNumber),
    postalCode: orNull(contact.postalCode),
    city: orNull(contact.city),
    region: orNull(contact.region),
    phone: orNull(contact.phone),
    email: orNull(contact.email),
    website: orNull(contact.website),
    openingHours: orNull(contact.openingHours),
    description: orNull(presentation.description),
    serviceAreas: presentation.serviceAreas,
    propertyTypes: presentation.propertyTypes,
    languages: presentation.languages,
    services: presentation.services,
  };
}

/** Champ concerné par un code d'erreur de l'API ; `null` pour une erreur générale. */
export function fieldOfErrorCode(form: AgencyInformationForm, code: string): AbstractControl | null {
  const fields: Record<string, AbstractControl> = {
    AGENCE_NAME_REQUIRED: form.controls.identity.controls.name,
    AGENCE_NAME_TOO_LONG: form.controls.identity.controls.name,
    AGENCE_FOUNDED_YEAR_INVALID: form.controls.identity.controls.foundedYear,
    AGENCE_POSTAL_CODE_INVALID: form.controls.contact.controls.postalCode,
    AGENCE_PHONE_INVALID: form.controls.contact.controls.phone,
    AGENCE_EMAIL_INVALID: form.controls.contact.controls.email,
    AGENCE_WEBSITE_INVALID: form.controls.contact.controls.website,
    AGENCE_DESCRIPTION_TOO_LONG: form.controls.presentation.controls.description,
    AGENCE_SERVICES_LIMIT_EXCEEDED: form.controls.presentation.controls.services,
  };
  return fields[code] ?? null;
}

/** Clé de traduction de l'erreur d'un champ touché ; `null` s'il est valide. */
export function controlErrorKey(control: AbstractControl): string | null {
  if (!control.touched || !control.errors) {
    return null;
  }

  const errors = control.errors;
  if (errors['server']) {
    return `agencyManagement.errors.${errors['server']}`;
  }
  if (errors['required']) {
    return 'agencyManagement.errors.required';
  }
  if (errors['maxlength']) {
    return 'agencyManagement.errors.tooLong';
  }
  return 'agencyManagement.errors.format';
}

function orNull(value: string): string | null {
  const trimmed = value.trim();
  return trimmed === '' ? null : trimmed;
}

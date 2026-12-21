import { HttpErrorResponse } from '@angular/common/http';

import {
  EMPTY_PASSWORD,
  PersonalValue,
  createPasswordForm,
  createPersonalForm,
  passwordFieldErrorKey,
  passwordServerError,
  personalRequest,
  sameIdentity,
  samePersonalValue,
  saveErrorKey,
} from './agency-my-profile-form';

const VALUE: PersonalValue = {
  givenName: 'Thomas',
  name: 'Dupont',
  phoneNumber: '',
  enterpriseNumber: 'BE0451.829.304',
  approvalNumber: 'IPI-501201',
  language: 'fr',
};

describe('agency-my-profile-form', () => {
  it('accepte un membre sans numéro d’entreprise', () => {
    const form = createPersonalForm();
    form.setValue({ ...VALUE, phoneNumber: '+32470112233', enterpriseNumber: '' });
    expect(form.valid).toBe(true);
  });

  it('ignore les espaces autour des valeurs pour décider s’il y a une modification', () => {
    expect(sameIdentity(VALUE, { ...VALUE, givenName: ' Thomas ' })).toBe(true);
    expect(samePersonalValue(VALUE, { ...VALUE, language: 'nl' })).toBe(false);
  });

  it('envoie un téléphone vide comme null, les numéros pro et l’e-mail enregistré', () => {
    expect(personalRequest(VALUE, 'thomas@horizon.be')).toEqual({
      givenName: 'Thomas',
      name: 'Dupont',
      email: 'thomas@horizon.be',
      phoneNumber: null,
      enterpriseNumber: 'BE0451.829.304',
      approvalNumber: 'IPI-501201',
    });
  });

  it('ne demande rien tant qu’aucun champ du mot de passe n’est rempli', () => {
    expect(passwordFieldErrorKey(EMPTY_PASSWORD, 'currentPassword')).toBeNull();
    expect(createPasswordForm().valid).toBe(true);
  });

  it('exige les trois champs dès que l’un est rempli', () => {
    const value = { ...EMPTY_PASSWORD, newPassword: 'Nouveau-mdp9' };

    expect(passwordFieldErrorKey(value, 'currentPassword')).toBe(
      'agencyManagement.myProfile.errors.required',
    );
    expect(passwordFieldErrorKey(value, 'confirmation')).toBe(
      'agencyManagement.myProfile.errors.required',
    );
  });

  it('vérifie les règles et la confirmation du nouveau mot de passe', () => {
    const value = { currentPassword: 'Actuel-1a', newPassword: 'faible', confirmation: 'autre' };

    expect(passwordFieldErrorKey(value, 'newPassword')).toBe(
      'agencyManagement.myProfile.errors.passwordRules',
    );
    expect(passwordFieldErrorKey(value, 'confirmation')).toBe(
      'agencyManagement.myProfile.errors.passwordMismatch',
    );

    const form = createPasswordForm();
    form.setValue({
      currentPassword: 'Actuel-1a',
      newPassword: 'Nouveau-mdp9',
      confirmation: 'Nouveau-mdp9',
    });
    expect(form.valid).toBe(true);
  });

  it('rattache les refus de l’API au bon champ', () => {
    const refus = (code: string) => new HttpErrorResponse({ status: 400, error: { code } });

    expect(passwordServerError(refus('CURRENT_PASSWORD_INCORRECT'))?.field).toBe('currentPassword');
    expect(passwordServerError(refus('PASSWORD_TOO_WEAK'))?.field).toBe('newPassword');
    expect(passwordServerError(refus('AUTRE'))).toBeNull();
  });

  it.each([
    [0, 'network'],
    [400, 'invalid'],
    [401, 'session'],
    [429, 'tooManyAttempts'],
    [500, 'server'],
  ])('traduit le statut %i en message général', (status, key) => {
    expect(saveErrorKey(new HttpErrorResponse({ status }))).toBe(
      `agencyManagement.myProfile.errors.${key}`,
    );
  });
});

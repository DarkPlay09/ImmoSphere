import { FormControl } from '@angular/forms';

import { passwordRuleStatus, passwordRulesValidator } from './password-rules';

describe('password-rules', () => {
  it('indique chaque règle respectée', () => {
    expect(passwordRuleStatus('Abcdefg1!')).toEqual({
      minLength: true,
      uppercase: true,
      lowercase: true,
      digit: true,
      special: true,
    });
  });

  it('signale les règles manquantes, y compris pour un champ vide', () => {
    expect(passwordRuleStatus('')).toEqual({
      minLength: false,
      uppercase: false,
      lowercase: false,
      digit: false,
      special: false,
    });
    expect(passwordRuleStatus('ÉCOLE-2026')).toMatchObject({
      uppercase: true,
      lowercase: false,
      special: true,
    });
  });

  it.each(['Court1!', 'sansmajuscule1!', 'SANSMINUSCULE1!', 'SansChiffre!', 'SansSpecial1'])(
    'refuse « %s »',
    (value) => {
      expect(passwordRulesValidator(new FormControl(value))).toEqual({ passwordRules: true });
    },
  );

  it('accepte un mot de passe conforme et laisse un champ vide à Validators.required', () => {
    expect(passwordRulesValidator(new FormControl('Nouveau-mdp9'))).toBeNull();
    expect(passwordRulesValidator(new FormControl(''))).toBeNull();
  });
});

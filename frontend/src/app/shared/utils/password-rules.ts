import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

export const PASSWORD_MIN_LENGTH = 8;

/** Règles d'un nouveau mot de passe, dans l'ordre d'affichage de l'indicateur. */
export const PASSWORD_RULES = ['minLength', 'uppercase', 'lowercase', 'digit', 'special'] as const;
export type PasswordRule = (typeof PASSWORD_RULES)[number];

const RULE_CHECKS: Record<PasswordRule, (value: string) => boolean> = {
  minLength: (value) => value.length >= PASSWORD_MIN_LENGTH,
  uppercase: (value) => /\p{Lu}/u.test(value),
  // Exigée par Identity côté API (RequireLowercase), en plus des règles de la maquette.
  lowercase: (value) => /\p{Ll}/u.test(value),
  digit: (value) => /\p{Nd}/u.test(value),
  special: (value) => /[^\p{L}\p{Nd}]/u.test(value),
};

/** Règles respectées par `value`, pour l'indicateur sous le champ. */
export function passwordRuleStatus(value: string): Record<PasswordRule, boolean> {
  return Object.fromEntries(
    PASSWORD_RULES.map((rule) => [rule, RULE_CHECKS[rule](value)]),
  ) as Record<PasswordRule, boolean>;
}

/** Erreur `passwordRules` si une règle n'est pas respectée ; un champ vide est laissé à `Validators.required`. */
export const passwordRulesValidator: ValidatorFn = (
  control: AbstractControl<string>,
): ValidationErrors | null => {
  const value = control.value ?? '';
  if (!value) {
    return null;
  }

  return PASSWORD_RULES.every((rule) => RULE_CHECKS[rule](value)) ? null : { passwordRules: true };
};

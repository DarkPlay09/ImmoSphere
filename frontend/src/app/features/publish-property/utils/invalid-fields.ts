import { AbstractControl } from '@angular/forms';

/** Champ contrôlé d'un formulaire, avec son libellé et son message d'erreur (clés de traduction). */
export interface ValidatedField {
  controlName: string;
  labelKey: string;
  messageKey: string;
}

/** Champs invalides dans l'ordre donné (celui de l'affichage), pour le résumé d'erreurs en haut du formulaire. */
export function invalidFields(
  controls: Record<string, AbstractControl>,
  fields: readonly ValidatedField[],
): ValidatedField[] {
  return fields.filter((field) => controls[field.controlName]?.invalid === true);
}

/**
 * Fait défiler jusqu'au premier champ invalide du formulaire (ordre du DOM) et lui donne le focus.
 * Renvoie `false` si aucun champ invalide n'est trouvé.
 */
export function focusFirstInvalidField(
  formElement: HTMLElement,
  controls: Record<string, AbstractControl>,
): boolean {
  const field = Array.from(formElement.querySelectorAll<HTMLElement>('[formcontrolname]')).find(
    (element) => controls[element.getAttribute('formcontrolname') ?? '']?.invalid === true,
  );
  return field ? focusField(field) : false;
}

/** Fait défiler jusqu'au champ nommé et lui donne le focus (lien du résumé d'erreurs). */
export function focusControl(formElement: HTMLElement, controlName: string): boolean {
  const field = formElement.querySelector<HTMLElement>(`[formcontrolname="${controlName}"]`);
  return field ? focusField(field) : false;
}

function focusField(field: HTMLElement): boolean {
  field.scrollIntoView({ block: 'center', behavior: 'smooth' });
  field.focus({ preventScroll: true });
  return true;
}

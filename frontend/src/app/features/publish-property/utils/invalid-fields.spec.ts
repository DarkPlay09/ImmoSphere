import { FormControl, Validators } from '@angular/forms';

import { focusControl, focusFirstInvalidField, invalidFields } from './invalid-fields';

describe('invalid-fields', () => {
  const fields = [
    { controlName: 'surface', labelKey: 'surface.label', messageKey: 'surface.error' },
    { controlName: 'energie', labelKey: 'energie.label', messageKey: 'energie.error' },
  ];
  const controls = () => ({
    surface: new FormControl<number | null>(120, Validators.required),
    energie: new FormControl<number | null>(null, Validators.required),
    annee: new FormControl<number | null>(0, Validators.min(1)),
  });
  const formWith = (...names: string[]): HTMLElement => {
    const form = document.createElement('form');
    form.innerHTML = names.map((name) => `<input formcontrolname="${name}" />`).join('');
    document.body.append(form);
    return form;
  };

  // jsdom n'implémente pas le défilement.
  const scrollIntoView = vi.fn();
  beforeEach(() => {
    scrollIntoView.mockClear();
    Element.prototype.scrollIntoView = scrollIntoView;
  });
  afterEach(() => document.body.replaceChildren());

  it('liste les champs invalides dans l’ordre du formulaire', () => {
    expect(invalidFields(controls(), fields)).toEqual([fields[1]]);
    expect(invalidFields({ ...controls(), energie: new FormControl(5) }, fields)).toEqual([]);
  });

  it('donne le focus au premier champ invalide dans l’ordre du DOM', () => {
    const form = formWith('surface', 'annee', 'energie');

    expect(focusFirstInvalidField(form, controls())).toBe(true);
    expect(document.activeElement?.getAttribute('formcontrolname')).toBe('annee');
    expect(scrollIntoView).toHaveBeenCalledWith({ block: 'center', behavior: 'smooth' });
  });

  it('ne déplace pas le focus quand tout est valide, et cible un champ nommé', () => {
    const form = formWith('surface');

    expect(focusFirstInvalidField(form, { surface: new FormControl(1) })).toBe(false);
    expect(focusControl(form, 'surface')).toBe(true);
    expect(document.activeElement?.getAttribute('formcontrolname')).toBe('surface');
    expect(focusControl(form, 'inconnu')).toBe(false);
  });
});

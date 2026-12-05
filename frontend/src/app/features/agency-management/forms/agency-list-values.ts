/** Ajoute une valeur saisie (espaces retirés) si elle n'est ni vide, ni déjà présente, ni au-delà du maximum. */
export function addValue(values: readonly string[], value: string, maxCount: number): string[] {
  const trimmed = value.trim();
  const exists = values.some((current) => current.localeCompare(trimmed, undefined, { sensitivity: 'base' }) === 0);
  return trimmed === '' || exists || values.length >= maxCount ? [...values] : [...values, trimmed];
}

export function removeValue(values: readonly string[], value: string): string[] {
  return values.filter((current) => current !== value);
}

/** Coche ou décoche un code d'une liste fermée (typologies, services). */
export function toggleValue(values: readonly string[], code: string): string[] {
  return values.includes(code) ? removeValue(values, code) : [...values, code];
}

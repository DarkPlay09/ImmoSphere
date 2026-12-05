const LETTER = /\p{L}/u;

/** Mots qui contiennent au moins une lettre, réduits à leurs seules lettres (ponctuation et parenthèses ignorées). */
function letterWords(name: string): string[] {
  return name
    .trim()
    .split(/\s+/)
    .map((word) => Array.from(word).filter((character) => LETTER.test(character)).join(''))
    .filter(Boolean);
}

/** Initiales des mots retenus ; un seul mot donne ses deux premières lettres. */
function initialsOf(words: string[]): string {
  if (words.length === 0) {
    return '?';
  }

  if (words.length === 1) {
    return Array.from(words[0]).slice(0, 2).join('').toUpperCase();
  }

  return words
    .map((word) => Array.from(word)[0])
    .join('')
    .toUpperCase();
}

/**
 * Génère les initiales d'une personne à partir de son nom complet (premier et dernier mot).
 */
export function getProfileInitials(name: string): string {
  const words = letterWords(name);

  return initialsOf(words.length > 1 ? [words[0], words[words.length - 1]] : words);
}

/**
 * Monogramme d'une organisation : initiales des deux premiers mots qui contiennent des lettres.
 * « Immo Meuse (démo) » donne « IM ».
 */
export function getMonogram(name: string): string {
  return initialsOf(letterWords(name).slice(0, 2));
}

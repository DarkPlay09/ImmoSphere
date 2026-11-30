import { toLocale } from '../../../features/agencies/utils/format-rating';

/** Suffixe des clés de traduction au singulier (`…basedOn` / `…basedOnOne`), comme dans la FAQ. */
const SINGULAR_SUFFIX = 'One';

/** Initiales affichées dans la pastille de l'auteur : premier et dernier mot (« Jean-Marc V. » → « JV »). */
export function authorInitials(authorName: string): string {
  const words = authorName.trim().split(/\s+/).filter(Boolean);
  if (words.length === 0) {
    return '';
  }

  const first = words[0]!;
  const last = words[words.length - 1]!;
  const initials = words.length === 1 ? first.charAt(0) : first.charAt(0) + last.charAt(0);
  return initials.toLocaleUpperCase();
}

/** Mois et année de publication selon la langue du site (« septembre 2026 »). Date invalide : chaîne vide. */
export function formatReviewDate(publishedAt: string, language: string | null | undefined): string {
  const date = new Date(publishedAt);
  if (Number.isNaN(date.getTime())) {
    return '';
  }

  return new Intl.DateTimeFormat(toLocale(language), { month: 'long', year: 'numeric' }).format(date);
}

/** Clé de traduction au singulier pour 1, au pluriel sinon. */
export function pluralKey(key: string, count: number): string {
  return count === 1 ? `${key}${SINGULAR_SUFFIX}` : key;
}

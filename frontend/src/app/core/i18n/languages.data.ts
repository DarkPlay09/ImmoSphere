import type { LanguageCode, LanguageOption } from './language.model';

export const LANGUAGES: LanguageOption[] = [
  { code: 'fr', label: 'Français' },
  { code: 'nl', label: 'Nederlands' },
  { code: 'de', label: 'Deutsch' },
  { code: 'en', label: 'English' },
];

export function supportedLanguage(value: string | null | undefined): LanguageCode | undefined {
  return LANGUAGES.find(({ code }) => code === value)?.code;
}

const STORAGE_KEY = 'preferredLanguage';

export function initialLanguage(): LanguageCode {
  try {
    const saved = supportedLanguage(localStorage.getItem(STORAGE_KEY));
    if (saved) return saved;
  } catch {
    // Le navigateur peut interdire le stockage local.
  }
  return supportedLanguage(globalThis.navigator?.language?.split('-')[0].toLowerCase()) ?? 'fr';
}

export function storeLanguage(code: LanguageCode): void {
  try {
    localStorage.setItem(STORAGE_KEY, code);
  } catch {
    // La langue reste disponible pour la session en cours.
  }
}

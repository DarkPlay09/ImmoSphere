import de from '../../../../public/i18n/de.json';
import en from '../../../../public/i18n/en.json';
import fr from '../../../../public/i18n/fr.json';
import nl from '../../../../public/i18n/nl.json';

type Translations = { [key: string]: string | Translations };

const LANGUAGES: Record<string, Translations> = { fr, nl, de, en };

function flatten(translations: Translations, prefix = ''): Record<string, string> {
  return Object.entries(translations).reduce<Record<string, string>>((flat, [key, value]) => {
    const path = prefix ? `${prefix}.${key}` : key;
    return typeof value === 'string' ? { ...flat, [path]: value } : { ...flat, ...flatten(value, path) };
  }, {});
}

const agencesKeys = (translations: Translations): Record<string, string> =>
  flatten({ agences: translations['agences'] as Translations });

const placeholders = (text: string): string[] => (text.match(/\{\{\s*\w+\s*\}\}/g) ?? []).sort();

const REFORMULATED_KEYS = [
  'agences.detail.aboutEyebrow',
  'agences.detail.specsTitle',
  'agences.detail.specs.zone',
  'agences.detail.specs.propertyTypes',
  'agences.detail.specs.transactionPoles',
  'agences.detail.specs.languages',
  'agences.detail.propertyTypeValues.APPARTEMENTS',
  'agences.detail.propertyTypeValues.MAISONS_DE_MAITRE',
  'agences.detail.serviceValues.VENTE',
  'agences.detail.serviceValues.LOCATION',
  'agences.detail.serviceValues.ACCOMPAGNEMENT_NOTARIAL',
  'agences.detail.tagValues.PROXIMITE_TRANSPORTS',
  'agences.detail.tagValues.ISOLATION_RENFORCEE',
  'agences.detail.tagValues.ESPACE_EXTERIEUR',
];

describe('Traductions des agences', () => {
  const reference = agencesKeys(fr);

  it.each(Object.keys(LANGUAGES))('ont exactement les mêmes clés en %s qu’en français', (language) => {
    expect(Object.keys(agencesKeys(LANGUAGES[language]!)).sort()).toEqual(Object.keys(reference).sort());
  });

  it.each(Object.keys(LANGUAGES))('gardent les mêmes paramètres qu’en français en %s', (language) => {
    const translations = agencesKeys(LANGUAGES[language]!);
    const mismatches = Object.entries(reference).filter(
      ([key, text]) => placeholders(translations[key] ?? '').join() !== placeholders(text).join(),
    );

    expect(mismatches).toEqual([]);
  });

  it.each(['en', 'de', 'nl'])('ne laissent aucun libellé français non traduit en %s', (language) => {
    const translations = agencesKeys(LANGUAGES[language]!);
    const untranslated = REFORMULATED_KEYS.filter(
      (key) => !translations[key]?.trim() || translations[key] === reference[key],
    );

    expect(untranslated).toEqual([]);
  });
});

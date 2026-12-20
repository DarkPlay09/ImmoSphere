import de from '../../../../public/i18n/de.json';
import en from '../../../../public/i18n/en.json';
import fr from '../../../../public/i18n/fr.json';
import nl from '../../../../public/i18n/nl.json';

type Translations = { [key: string]: string | Translations };

/** Clés `avis.*` utilisées par `shared/avis`, la section de la page d'agence et les avis du vendeur d'un bien. */
const USED_KEYS = [
  'avis.stars.label',
  'avis.badge.reviews',
  'avis.badge.reviewsOne',
  'avis.badge.noRating',
  'avis.summary.basedOn',
  'avis.summary.basedOnOne',
  'avis.summary.noRating',
  'avis.summary.distributionLabel',
  'avis.summary.distributionRow',
  'avis.summary.distributionRowOne',
  'avis.summary.reputation.excellent',
  'avis.summary.reputation.veryGood',
  'avis.summary.reputation.good',
  'avis.summary.reputation.average',
  'avis.summary.reputation.poor',
  'avis.card.comment',
  'avis.card.report',
  'avis.card.reported',
  'avis.card.reportedExplanation',
  'avis.card.officialReply',
  'avis.list.empty',
  'avis.list.shown',
  'avis.list.shownOne',
  'avis.list.loadMore',
  'avis.list.loadingMore',
  'avis.list.loadMoreError',
  'avis.list.retry',
  'avis.section.eyebrow',
  'avis.section.title',
  'avis.section.subtitle',
  'avis.section.loading',
  'avis.section.loadError',
  'avis.section.retry',
  'avis.seller.reviews',
  'avis.seller.reviewsOne',
  'avis.seller.noRating',
  'avis.seller.ratingUnavailable',
  'avis.seller.seeAll',
  'avis.seller.seeAllOne',
  'avis.seller.empty',
  'avis.seller.pageTitle',
  'avis.seller.pageSubtitle',
  'avis.seller.backToProperty',
];

const LANGUAGES: Record<string, Translations> = { fr, nl, de, en };

/** Toutes les clés feuilles, en notation pointée. */
function flatten(translations: Translations, prefix = ''): Record<string, string> {
  return Object.entries(translations).reduce<Record<string, string>>((flat, [key, value]) => {
    const path = prefix ? `${prefix}.${key}` : key;
    return typeof value === 'string' ? { ...flat, [path]: value } : { ...flat, ...flatten(value, path) };
  }, {});
}

const avisKeys = (translations: Translations): Record<string, string> =>
  flatten({ avis: translations['avis'] as Translations });

const reportKeys = (translations: Translations): Record<string, string> =>
  flatten({ reviewReport: translations['reviewReport'] as Translations });

const placeholders = (text: string): string[] => (text.match(/\{\{\s*\w+\s*\}\}/g) ?? []).sort();

describe('Traductions des avis', () => {
  const reference = avisKeys(fr);

  it('contiennent toutes les clés utilisées par le code', () => {
    expect(USED_KEYS.filter((key) => !(key in reference))).toEqual([]);
  });

  it('ne contiennent aucune clé inutilisée', () => {
    expect(Object.keys(reference).filter((key) => !USED_KEYS.includes(key))).toEqual([]);
  });

  it.each(Object.keys(LANGUAGES))('ont les mêmes clés en %s qu’en français', (language) => {
    expect(Object.keys(avisKeys(LANGUAGES[language]!)).sort()).toEqual(Object.keys(reference).sort());
  });

  it.each(Object.keys(LANGUAGES))('gardent les mêmes paramètres qu’en français en %s', (language) => {
    const translations = avisKeys(LANGUAGES[language]!);

    const mismatches = Object.entries(reference).filter(
      ([key, text]) => placeholders(translations[key] ?? '').join() !== placeholders(text).join(),
    );

    expect(mismatches).toEqual([]);
  });

  describe('Signalement d’un avis (reviewReport)', () => {
    const reportReference = reportKeys(fr);

    it.each(Object.keys(LANGUAGES))('ont les mêmes clés de signalement en %s qu’en français', (language) => {
      expect(Object.keys(reportKeys(LANGUAGES[language]!)).sort()).toEqual(Object.keys(reportReference).sort());
    });

    it.each(Object.keys(LANGUAGES))('gardent les mêmes paramètres de signalement en %s qu’en français', (language) => {
      const translations = reportKeys(LANGUAGES[language]!);
      const mismatches = Object.entries(reportReference).filter(
        ([key, text]) => placeholders(translations[key] ?? '').join() !== placeholders(text).join(),
      );
      expect(mismatches).toEqual([]);
    });
  });
});

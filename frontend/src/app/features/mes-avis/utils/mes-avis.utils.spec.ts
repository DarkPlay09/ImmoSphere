import { HttpErrorResponse } from '@angular/common/http';
import { FormControl } from '@angular/forms';

import { buildAchat, buildAvis } from '../data/achat-avis.mock';
import {
  COMMENT_MAX_LENGTH,
  PROPERTY_IMAGE_FALLBACK,
  RATING_OPTIONS,
  errorKey,
  formatLongDate,
  groupAchats,
  isUnauthorized,
  notBlank,
  propertyImage,
  trimmedMaxLength,
} from './mes-avis.utils';

const httpError = (status: number, error: unknown = null): HttpErrorResponse => new HttpErrorResponse({ status, error });

describe('mes-avis.utils', () => {
  it('propose les notes de 1 à 5 dans la liste déroulante', () => {
    expect(RATING_OPTIONS).toEqual([1, 2, 3, 4, 5]);
  });

  it('sépare les achats à évaluer des achats déjà évalués en gardant l’ordre reçu', () => {
    const achats = [buildAchat(3), buildAchat(2, { review: buildAvis() }), buildAchat(1)];

    const { aEvaluer, publies } = groupAchats(achats);

    expect(aEvaluer.map((a) => a.venteId)).toEqual([3, 1]);
    expect(publies.map((a) => a.venteId)).toEqual([2]);
  });

  it.each([
    ['AVIS_COMMENT_REQUIRED', 400],
    ['AVIS_RATING_INVALID', 400],
    ['VENTE_NOT_FOUND', 404],
    ['AVIS_NOT_FOUND', 404],
    ['AVIS_ALREADY_EXISTS', 409],
    ['AUTHENTICATION_REQUIRED', 401],
  ])('traduit le code %s renvoyé par l’API', (code, status) => {
    expect(errorKey(httpError(status, { code, message: '…' }))).toBe(`mesAvis.errors.${code}`);
  });

  it.each([
    ['une erreur réseau', httpError(0), 'mesAvis.errors.network'],
    ['un code inconnu', httpError(400, { code: 'AUTRE' }), 'mesAvis.errors.unexpected'],
    ['une erreur 500 sans corps', httpError(500), 'mesAvis.errors.unexpected'],
    ['une erreur hors HTTP', new Error('boum'), 'mesAvis.errors.unexpected'],
  ])('donne un message générique pour %s', (_cas, error, key) => {
    expect(errorKey(error)).toBe(key);
  });

  it('reconnaît une session absente (401)', () => {
    expect(isUnauthorized(httpError(401))).toBe(true);
    expect(isUnauthorized(httpError(404))).toBe(false);
  });

  it('formate une date complète selon la langue et ignore une date invalide', () => {
    expect(formatLongDate('2026-06-15T10:00:00Z', 'fr')).toBe('15 juin 2026');
    expect(formatLongDate('2026-06-15T10:00:00Z', 'en')).toBe('15 June 2026');
    expect(formatLongDate('pas une date', 'fr')).toBe('');
  });

  it('remplace une image absente par l’image par défaut', () => {
    expect(propertyImage('/images/villa.png')).toBe('/images/villa.png');
    expect(propertyImage(null)).toBe(PROPERTY_IMAGE_FALLBACK);
    expect(propertyImage('  ')).toBe(PROPERTY_IMAGE_FALLBACK);
  });

  it.each([[''], ['   '], ['\n\t'], [null]])('refuse le message vide %j', (value) => {
    expect(notBlank(new FormControl<string | null>(value))).toEqual({ required: true });
  });

  it('accepte un message non vide', () => {
    expect(notBlank(new FormControl('Bien'))).toBeNull();
  });

  it('mesure la longueur maximale sans les espaces de début et de fin, comme le back', () => {
    const atLimit = 'a'.repeat(COMMENT_MAX_LENGTH);

    expect(trimmedMaxLength(new FormControl(`  ${atLimit}  `))).toBeNull();
    expect(trimmedMaxLength(new FormControl(`${atLimit}a`))).toEqual({
      maxlength: { requiredLength: COMMENT_MAX_LENGTH, actualLength: COMMENT_MAX_LENGTH + 1 },
    });
  });
});

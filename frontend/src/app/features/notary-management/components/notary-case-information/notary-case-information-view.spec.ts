import { describe, expect, it } from 'vitest';

import {
  formatCaseInformationNumber,
  formatCaseAgreedPrice,
  resolveCaseProgress,
} from './notary-case-information-view';

describe('Notary case information view', () => {
  // ==========================================
  // FORMATAGE DES NOMBRES
  // ==========================================

  describe('formatCaseInformationNumber', () => {
    it('should format an actual number', () => {
      expect(formatCaseInformationNumber(94, 'fr-BE')).toBe('94');
    });

    it('should preserve zero values', () => {
      expect(formatCaseInformationNumber(0, 'fr-BE')).toBe('0');
    });

    it('should format negative floor values', () => {
      expect(formatCaseInformationNumber(-1, 'fr-BE')).toBe('-1');
    });

    it('should use the selected locale', () => {
      expect(formatCaseInformationNumber(12.5, 'fr-BE')).toBe('12,5');

      expect(formatCaseInformationNumber(12.5, 'en-GB')).toBe('12.5');
    });

    it.each([null, undefined, Number.NaN, Number.POSITIVE_INFINITY, Number.NEGATIVE_INFINITY])(
      'should reject unavailable or invalid numbers: %s',
      (value) => {
        expect(formatCaseInformationNumber(value, 'fr-BE')).toBe('—');
      },
    );
  });

  // ==========================================
  // FORMATAGE DU PRIX CONVENU
  // ==========================================

  describe('formatCaseAgreedPrice', () => {
    it('should format a price in euros', () => {
      expect(formatCaseAgreedPrice(285000, 'en-GB')).toBe('€285,000');
    });

    it('should preserve decimal values', () => {
      expect(formatCaseAgreedPrice(1250.5, 'en-GB')).toBe('€1,250.5');
    });

    it('should preserve an actual zero price', () => {
      expect(formatCaseAgreedPrice(0, 'en-GB')).toBe('€0');
    });

    it.each([null, undefined, -100, Number.NaN, Number.POSITIVE_INFINITY])(
      'should reject invalid prices: %s',
      (value) => {
        expect(formatCaseAgreedPrice(value, 'fr-BE')).toBe('—');
      },
    );
  });

  // ==========================================
  // PROGRESSION DE L'ACTE
  // ==========================================

  describe('resolveCaseProgress', () => {
    it.each([0, 25, 50.5, 75, 100])('should preserve valid progress: %s', (value) => {
      expect(resolveCaseProgress(value)).toBe(value);
    });

    it.each([
      null,
      undefined,
      -1,
      101,
      Number.NaN,
      Number.POSITIVE_INFINITY,
      Number.NEGATIVE_INFINITY,
    ])('should reject invalid progress: %s', (value) => {
      expect(resolveCaseProgress(value)).toBeNull();
    });
  });
});

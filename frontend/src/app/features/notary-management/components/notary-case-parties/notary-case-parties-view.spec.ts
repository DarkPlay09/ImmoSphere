import { describe, expect, it } from 'vitest';

import type { NotaryCaseParties } from '../../models/notary-case-parties.model';

import {
  notaryPartyCards,
  notaryPartyEmailHref,
  notaryPartyPhoneHref,
  NOTARY_CASE_PARTIES_KEYS,
} from './notary-case-parties-view';

// ==========================================
// DONNÉES EXCLUSIVEMENT RÉSERVÉES AUX TESTS
// ==========================================

const PARTIES: NotaryCaseParties = {
  client: {
    clientId: 'client-test',

    name: 'Client Test',

    avatarUrl: null,

    email: 'client@example.com',

    phone: '+32 470 00 00 00',

    civilStatusLabel: null,

    legalAddress: null,

    legalLanguageLabel: null,

    nationalRegisterVerified: true,

    isPrincipalBuyer: true,

    isMandant: true,
  },

  owner: null,

  agency: null,
};

describe('Notary case parties view', () => {
  // ==========================================
  // MODE APERÇU
  // ==========================================

  describe('preview mode', () => {
    it('should display the three empty cards', () => {
      expect(notaryPartyCards(null, true).map((card) => card.kind)).toEqual([
        'client',
        'owner',
        'agency',
      ]);
    });

    it('should never display actual data in preview', () => {
      const cards = notaryPartyCards(
        PARTIES,

        true,
      );

      expect(cards.every((card) => card.name === null)).toBe(true);
    });

    it('should disable contact and profile actions', () => {
      const cards = notaryPartyCards(
        PARTIES,

        true,
      );

      expect(cards.every((card) => card.emailHref === null && card.profileId === null)).toBe(true);
    });

    it('should not create fictional field values', () => {
      expect(
        notaryPartyCards(null, true)
          .flatMap((card) => card.fields)
          .every((field) => field.value === null),
      ).toBe(true);
    });
  });

  // ==========================================
  // PARTIES RÉELLES
  // ==========================================

  describe('actual parties', () => {
    it('should return no cards for unavailable data', () => {
      expect(notaryPartyCards(null)).toEqual([]);
    });

    it('should only display existing parties', () => {
      expect(notaryPartyCards(PARTIES).map((card) => card.kind)).toEqual(['client']);
    });

    it('should preserve the actual client identifier', () => {
      expect(notaryPartyCards(PARTIES)[0]?.profileId).toBe('client-test');
    });

    it('should display a confirmed verification', () => {
      expect(notaryPartyCards(PARTIES)[0]?.verification?.labelKey).toBe(
        `${NOTARY_CASE_PARTIES_KEYS}.verified`,
      );
    });

    it('should not display unconfirmed verifications', () => {
      expect(
        notaryPartyCards({
          ...PARTIES,

          client: {
            ...PARTIES.client!,

            nationalRegisterVerified: null,
          },
        })[0]?.verification,
      ).toBeNull();
    });

    it('should not assume the buyer role', () => {
      expect(
        notaryPartyCards({
          ...PARTIES,

          client: {
            ...PARTIES.client!,

            isPrincipalBuyer: null,
          },
        })[0]?.roleKey,
      ).toBe(`${NOTARY_CASE_PARTIES_KEYS}.client`);
    });
  });

  // ==========================================
  // CONTACT PAR E-MAIL
  // ==========================================

  describe('notaryPartyEmailHref', () => {
    it('should create a valid mailto link', () => {
      expect(notaryPartyEmailHref('client@example.com')).toBe('mailto:client@example.com');
    });

    it('should trim surrounding whitespace', () => {
      expect(notaryPartyEmailHref(' client@example.com ')).toBe('mailto:client@example.com');
    });

    it.each([
      null,
      undefined,
      '',
      'invalid-email',
      'javascript:alert(1)',
      'client@example.com?subject=test',
      'client@example.com\r\nBcc:other@example.com',
    ])('should reject invalid email values: %s', (value) => {
      expect(notaryPartyEmailHref(value)).toBeNull();
    });
  });

  // ==========================================
  // CONTACT PAR TÉLÉPHONE
  // ==========================================

  describe('notaryPartyPhoneHref', () => {
    it('should normalize international phone numbers', () => {
      expect(notaryPartyPhoneHref('+32 470 00 00 00')).toBe('tel:+32470000000');
    });

    it('should remove formatting characters', () => {
      expect(notaryPartyPhoneHref('04 222-33-44')).toBe('tel:042223344');
    });

    it.each([
      null,
      undefined,
      '',
      '123',
      'invalid-number',
      'javascript:alert(1)',
      '+32 470 00 00 00?test',
    ])('should reject invalid phone values: %s', (value) => {
      expect(notaryPartyPhoneHref(value)).toBeNull();
    });
  });
});

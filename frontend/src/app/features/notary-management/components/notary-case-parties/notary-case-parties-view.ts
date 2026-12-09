import type { NotaryCaseParties } from '../../models/notary-case-parties.model';

// ==========================================
// CONFIGURATION
// ==========================================

export const NOTARY_CASE_PARTIES_KEYS = 'notaryManagement.cases.detail.parties';

export const NOTARY_CASE_PARTIES_ICONS = 'icons/notary-case-parties';

// ==========================================
// TYPES DE PRÉSENTATION
// ==========================================

export type NotaryPartyKind = 'client' | 'owner' | 'agency';

export interface NotaryPartyField {
  id: string;

  labelKey: string;

  iconSrc: string;

  value: string | null;

  secondaryValue?: string | null;

  href?: string | null;

  badge?: boolean;
}

export interface NotaryPartyVerification {
  labelKey: string;

  iconSrc: string;

  params?: Record<string, string>;
}

export interface NotaryPartyCard {
  kind: NotaryPartyKind;

  roleKey: string;

  roleIconSrc: string;

  relationshipKey: string | null;

  name: string | null;

  avatarUrl: string | null;

  subtitle: string | null;

  verification: NotaryPartyVerification | null;

  emailHref: string | null;

  profileId: string | null;

  fields: readonly NotaryPartyField[];
}

// ==========================================
// NORMALISATION DES TEXTES
// ==========================================

function text(value: string | null | undefined): string | null {
  return value?.trim() || null;
}

// ==========================================
// LIENS DE CONTACT
// ==========================================

export function notaryPartyEmailHref(value: string | null | undefined): string | null {
  const email = text(value);

  if (!email || !/^[a-z0-9.!#$%&'*+/=_`{|}~^-]+@[a-z0-9-]+(?:\.[a-z0-9-]+)+$/i.test(email)) {
    return null;
  }

  return `mailto:${encodeURIComponent(email).replace(/%40/g, '@')}`;
}

export function notaryPartyPhoneHref(value: string | null | undefined): string | null {
  const phone = text(value);

  if (!phone || !/^\+?[\d\s().-]+$/.test(phone)) {
    return null;
  }

  const normalized = phone.replace(/[\s().-]/g, '');

  return /^\+?\d{5,15}$/.test(normalized) ? `tel:${normalized}` : null;
}

// ==========================================
// CRÉATION DES CHAMPS
// ==========================================

function field(
  id: string,

  icon: string,

  value: string | null | undefined,

  options: Pick<NotaryPartyField, 'href' | 'secondaryValue' | 'badge'> = {},
): NotaryPartyField {
  return {
    id,

    labelKey: `${NOTARY_CASE_PARTIES_KEYS}.${id}`,

    iconSrc: `${NOTARY_CASE_PARTIES_ICONS}/${icon}.svg`,

    value: text(value),

    ...options,
  };
}

// ==========================================
// CARTES DES PARTIES
// ==========================================

export function notaryPartyCards(
  parties: NotaryCaseParties | null | undefined,

  preview = false,
): NotaryPartyCard[] {
  const keys = NOTARY_CASE_PARTIES_KEYS;

  const icons = NOTARY_CASE_PARTIES_ICONS;

  const client = preview ? null : (parties?.client ?? null);

  const owner = preview ? null : (parties?.owner ?? null);

  const agency = preview ? null : (parties?.agency ?? null);

  const cards: NotaryPartyCard[] = [];

  // ==========================================
  // CLIENT
  // ==========================================

  if (preview || client) {
    cards.push({
      kind: 'client',

      roleKey: client?.isPrincipalBuyer ? `${keys}.clientBuyer` : `${keys}.client`,

      roleIconSrc: `${icons}/client.svg`,

      relationshipKey: client?.isMandant ? `${keys}.mandant` : null,

      name: text(client?.name),

      avatarUrl: text(client?.avatarUrl),

      subtitle: text(client?.civilStatusLabel),

      verification:
        client?.nationalRegisterVerified === true
          ? {
              labelKey: `${keys}.verified`,

              iconSrc: `${icons}/verified.svg`,
            }
          : null,

      emailHref: notaryPartyEmailHref(client?.email),

      profileId: text(client?.clientId),

      fields: [
        field('email', 'mail', client?.email, {
          href: notaryPartyEmailHref(client?.email),
        }),

        field('phone', 'phone', client?.phone, {
          href: notaryPartyPhoneHref(client?.phone),
        }),

        field('address', 'location', client?.legalAddress),

        field('language', 'language', client?.legalLanguageLabel),
      ],
    });
  }

  // ==========================================
  // PROPRIÉTAIRE
  // ==========================================

  if (preview || owner) {
    cards.push({
      kind: 'owner',

      roleKey: owner?.isSeller ? `${keys}.ownerSeller` : `${keys}.owner`,

      roleIconSrc: `${icons}/owner.svg`,

      relationshipKey: owner?.isTransferringParty ? `${keys}.sellerParty` : null,

      name: text(owner?.name),

      avatarUrl: text(owner?.avatarUrl),

      subtitle: text(owner?.ownershipLabel),

      verification:
        owner?.representedByNotary === true
          ? {
              labelKey: `${keys}.represented`,

              iconSrc: `${icons}/represented.svg`,
            }
          : null,

      emailHref: notaryPartyEmailHref(owner?.email),

      profileId: null,

      fields: [
        field('email', 'mail', owner?.email, {
          href: notaryPartyEmailHref(owner?.email),
        }),

        field('phone', 'phone', owner?.phone, {
          href: notaryPartyPhoneHref(owner?.phone),
        }),

        field('sellerNotary', 'notary', owner?.notaryName, {
          secondaryValue: text(owner?.notaryOfficeLabel),
        }),

        field('coordination', 'coordination', owner?.coordinationLabel, {
          badge: true,
        }),
      ],
    });
  }

  // ==========================================
  // AGENCE IMMOBILIÈRE
  // ==========================================

  if (preview || agency) {
    const ipi = text(agency?.ipiNumber);

    cards.push({
      kind: 'agency',

      roleKey: `${keys}.agency`,

      roleIconSrc: `${icons}/agency.svg`,

      relationshipKey: null,

      name: text(agency?.name),

      avatarUrl: text(agency?.avatarUrl),

      subtitle: text(agency?.agentName),

      verification:
        agency?.ipiVerified === true && ipi
          ? {
              labelKey: `${keys}.ipi`,

              iconSrc: `${icons}/ipi.svg`,

              params: {
                number: ipi,
              },
            }
          : null,

      emailHref: notaryPartyEmailHref(agency?.email),

      profileId: text(agency?.publicAgencyId),

      fields: [
        field('email', 'mail', agency?.email, {
          href: notaryPartyEmailHref(agency?.email),
        }),

        field('directPhone', 'phone', agency?.phone, {
          href: notaryPartyPhoneHref(agency?.phone),
        }),

        field(
          agency?.exclusiveMandate === true ? 'exclusiveMandate' : 'mandate',

          'mandate',

          agency?.mandateLabel,
        ),

        field('agencyAddress', 'agency-address', agency?.officeAddress),
      ],
    });
  }

  return cards;
}

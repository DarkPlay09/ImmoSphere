export type RichTextColorCode =
  | 'default'
  | 'primary'
  | 'plum'
  | 'navy'
  | 'blue'
  | 'teal'
  | 'green'
  | 'amber'
  | 'rust'
  | 'crimson';

export interface RichTextColorOption {
  readonly code: RichTextColorCode;
  readonly hex: string;
  readonly labelKey: string;
}

/** Palette accessible (contraste >= 4.5:1 sur fond blanc), activée uniquement pour les CGU. */
export const RICH_TEXT_COLORS: readonly RichTextColorOption[] = [
  { code: 'default', hex: '#1b1b20', labelKey: 'richText.colors.default' },
  { code: 'primary', hex: '#521453', labelKey: 'richText.colors.primary' },
  { code: 'plum', hex: '#6c2d6b', labelKey: 'richText.colors.plum' },
  { code: 'navy', hex: '#1d3557', labelKey: 'richText.colors.navy' },
  { code: 'blue', hex: '#0b5394', labelKey: 'richText.colors.blue' },
  { code: 'teal', hex: '#0f5c5c', labelKey: 'richText.colors.teal' },
  { code: 'green', hex: '#1b5e20', labelKey: 'richText.colors.green' },
  { code: 'amber', hex: '#8a4b00', labelKey: 'richText.colors.amber' },
  { code: 'rust', hex: '#9a3412', labelKey: 'richText.colors.rust' },
  { code: 'crimson', hex: '#991b1b', labelKey: 'richText.colors.crimson' },
];

export const RICH_TEXT_COLOR_MAP: Readonly<Record<string, string>> = Object.fromEntries(
  RICH_TEXT_COLORS.map((c) => [c.code, c.hex]),
);

export type RichTextBlockStyle = 'normal' | 'heading' | 'subheading';
export type RichTextInlineStyle = 'bold' | 'italic';

export type RichTextSegment =
  | {
      readonly kind: 'text';
      readonly text: string;
      readonly colorHex: string | null;
      readonly bold: boolean;
      readonly italic: boolean;
    }
  | {
      readonly kind: 'link';
      readonly label: string;
      readonly href: string;
      readonly colorHex: string | null;
      readonly bold: boolean;
      readonly italic: boolean;
    };

export interface RichTextLinkPreview {
  readonly href: string;
  readonly domain: string;
}

export type RichTextBlock =
  | { readonly kind: 'heading'; readonly text: string; readonly segments: readonly RichTextSegment[] }
  | { readonly kind: 'subheading'; readonly text: string; readonly segments: readonly RichTextSegment[] }
  | {
      readonly kind: 'paragraph';
      readonly segments: readonly RichTextSegment[];
      readonly linkPreviews: readonly RichTextLinkPreview[];
    }
  | {
      readonly kind: 'video';
      readonly videoId: string;
      readonly sourceUrl: string;
      readonly thumbnailUrl: string;
      readonly embedUrl: string;
    };

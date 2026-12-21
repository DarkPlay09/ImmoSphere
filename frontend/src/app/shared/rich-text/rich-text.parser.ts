import {
  RICH_TEXT_COLOR_MAP,
  type RichTextBlock,
  type RichTextBlockStyle,
  type RichTextColorCode,
  type RichTextInlineStyle,
  type RichTextLinkPreview,
  type RichTextSegment,
} from './rich-text.model';

const HEADING_PREFIX = '## ';
const SUBHEADING_PREFIX = '### ';
const YOUTUBE_VIDEO_ID_PATTERN = /^[A-Za-z0-9_-]{11}$/;
const YOUTUBE_EMBED_PREFIX = 'https://www.youtube-nocookie.com/embed/';
const YOUTUBE_EMBED_URL_PATTERN =
  /^https:\/\/www\.youtube-nocookie\.com\/embed\/[A-Za-z0-9_-]{11}(?:\?autoplay=1)?$/;
const YOUTUBE_WATCH_HOSTS = new Set(['youtube.com', 'www.youtube.com', 'm.youtube.com']);
const YOUTUBE_SHORT_HOSTS = new Set(['youtu.be', 'www.youtu.be']);

const TRAILING_PUNCTUATION_PATTERN = /[.,;:!?)\]*]+$/;
const COLOR_SPAN_PATTERN = /\{color:([a-zA-Z0-9_-]+)\}([\s\S]*?)\{\/color\}/g;
const MARKDOWN_LINK_PATTERN = /\[([^\]\n]+)\]\(((?:[^()\n]|\([^()\n]*\))+)\)/g;

const SCRIPT_STYLE_BLOCK_PATTERN = /<(script|style)\b[^>]*>[\s\S]*?<\/\1>/gi;
const HTML_TAG_PATTERN = /<[^>]+>/g;
const DANGEROUS_SCHEME_PATTERN = /\b(?:javascript|vbscript|data)\s*:/gi;
const EVENT_HANDLER_PATTERN = /\bon[a-z]+\s*=/gi;

/** Tokenisation inline ordonnée : couleur, lien Markdown, gras+italique, gras, italique, URL nue. */
const INLINE_TOKEN_PATTERN =
  /\{color:([a-zA-Z0-9_-]+)\}([\s\S]*?)\{\/color\}|\[([^\]\n]+)\]\((https?:\/\/[^\s)<>"]+)\)|\*\*\*([^\n*](?:[^\n]*?[^\n*])?)\*\*\*|\*\*([^\n*](?:[^\n]*?[^\n*])?)\*\*|(?<!\*)\*([^\s*](?:[^\n*]*?[^\s*])?)\*(?!\*)|(https?:\/\/[^\s<>"]+)/gi;

interface InlineStyleState {
  readonly colorHex: string | null;
  readonly bold: boolean;
  readonly italic: boolean;
}

const DEFAULT_INLINE_STATE: InlineStyleState = { colorHex: null, bold: false, italic: false };

/** Vérifie que l'URL d'intégration YouTube est strictement conforme à la liste blanche nocookie. */
export function isAllowedRichTextYouTubeEmbedUrl(url: string): boolean {
  return YOUTUBE_EMBED_URL_PATTERN.test(url);
}

/**
 * Extrait un identifiant YouTube de 11 caractères à partir des 3 formes autorisées :
 * `youtube.com/watch?v=ID`, `youtu.be/ID` et `youtube.com/shorts/ID`.
 */
export function extractRichTextYouTubeVideoId(candidate: string): string | null {
  const trimmed = candidate.trim();
  if (!trimmed || /\s/.test(trimmed)) {
    return null;
  }

  const parsed = parseSafeHttpUrl(trimmed);
  if (!parsed) {
    return null;
  }

  const host = parsed.hostname.toLowerCase();
  if (YOUTUBE_WATCH_HOSTS.has(host)) {
    if (parsed.pathname === '/watch') {
      const id = parsed.searchParams.get('v') ?? '';
      return YOUTUBE_VIDEO_ID_PATTERN.test(id) ? id : null;
    }

    const shortsMatch = /^\/shorts\/([A-Za-z0-9_-]{11})(?:\/)?$/.exec(parsed.pathname);
    if (shortsMatch) {
      return shortsMatch[1];
    }
  }

  if (YOUTUBE_SHORT_HOSTS.has(host)) {
    const segment = parsed.pathname.replace(/^\/+/, '').replace(/\/+$/, '');
    if (!segment.includes('/') && YOUTUBE_VIDEO_ID_PATTERN.test(segment)) {
      return segment;
    }
  }

  return null;
}

/** Assainit strictement toute saisie contre HTML brut, scripts, `javascript:`, liens non-http(s) et `on*=`. */
export function sanitizeRichText(raw: string, allowColors: boolean): string {
  if (!raw) {
    return '';
  }

  let cleaned = raw.replace(/\r\n?/g, '\n');
  cleaned = cleaned.replace(SCRIPT_STYLE_BLOCK_PATTERN, '');
  cleaned = cleaned.replace(HTML_TAG_PATTERN, '');
  cleaned = cleaned.replace(MARKDOWN_LINK_PATTERN, (_full, label: string, url: string) =>
    parseSafeHttpUrl(url.trim()) ? `[${label}](${url.trim()})` : label,
  );
  cleaned = cleaned.replace(DANGEROUS_SCHEME_PATTERN, '');
  cleaned = cleaned.replace(EVENT_HANDLER_PATTERN, '');

  cleaned = cleaned.replace(COLOR_SPAN_PATTERN, (_full, rawCode: string, inner: string) => {
    const code = rawCode.trim().toLowerCase();
    return allowColors && code in RICH_TEXT_COLOR_MAP ? `{color:${code}}${inner}{/color}` : inner;
  });

  return cleaned;
}

/** Retire toute syntaxe riche (`##`, `**`, `*`, `{color:...}`, liens Markdown) pour un aperçu texte brut. */
export function stripRichTextFormatting(raw: string): string {
  if (!raw) {
    return '';
  }
  return sanitizeRichText(raw, false)
    .replace(/^#{2,3}\s+/gm, '')
    .replace(MARKDOWN_LINK_PATTERN, '$1')
    .replace(/\*\*\*([\s\S]*?)\*\*\*/g, '$1')
    .replace(/\*\*([\s\S]*?)\*\*/g, '$1')
    .replace(/(?<!\*)\*([^\s*](?:[^\n*]*?[^\s*])?)\*(?!\*)/g, '$1')
    .replace(/\s+/g, ' ')
    .trim();
}

/**
 * Parse un texte riche assaini en blocs typés (titre `##`, sous-titre `###`, paragraphe avec gras/italique/liens
 * et cartes d'aperçu, vidéo YouTube sur sa ligne). Rétrocompatible avec le format lot G3.
 */
export function parseRichText(raw: string, allowColors: boolean): RichTextBlock[] {
  const sanitized = sanitizeRichText(raw, allowColors);
  const lines = sanitized.split('\n');
  const blocks: RichTextBlock[] = [];
  let paragraphLines: string[] = [];

  const flushParagraph = (): void => {
    if (paragraphLines.length === 0) {
      return;
    }
    const joined = paragraphLines.join(' ');
    const segments = parseInlineRichSegments(joined, allowColors);
    const linkPreviews = extractLinkPreviews(segments);
    blocks.push({ kind: 'paragraph', segments, linkPreviews });
    paragraphLines = [];
  };

  for (const line of lines) {
    const trimmed = line.trim();
    if (!trimmed) {
      flushParagraph();
      continue;
    }

    if (trimmed.startsWith(SUBHEADING_PREFIX)) {
      const content = trimmed.slice(SUBHEADING_PREFIX.length).trim();
      if (content) {
        flushParagraph();
        blocks.push({
          kind: 'subheading',
          text: stripRichTextFormatting(content),
          segments: parseInlineRichSegments(content, allowColors),
        });
        continue;
      }
    }

    if (trimmed.startsWith(HEADING_PREFIX)) {
      const content = trimmed.slice(HEADING_PREFIX.length).trim();
      if (content) {
        flushParagraph();
        blocks.push({
          kind: 'heading',
          text: stripRichTextFormatting(content),
          segments: parseInlineRichSegments(content, allowColors),
        });
        continue;
      }
    }

    const videoId = extractRichTextYouTubeVideoId(trimmed);
    if (videoId) {
      flushParagraph();
      blocks.push({
        kind: 'video',
        videoId,
        sourceUrl: trimmed,
        thumbnailUrl: `https://i.ytimg.com/vi/${videoId}/hqdefault.jpg`,
        embedUrl: `${YOUTUBE_EMBED_PREFIX}${videoId}`,
      });
      continue;
    }

    paragraphLines.push(trimmed);
  }

  flushParagraph();
  return blocks;
}

/** Sérialise des blocs structurés vers le format texte rétrocompatible (aller-retour). */
export function serializeRichTextBlocks(blocks: readonly RichTextBlock[]): string {
  return blocks
    .map((block) => {
      switch (block.kind) {
        case 'heading':
          return `${HEADING_PREFIX}${serializeSegments(block.segments)}`;
        case 'subheading':
          return `${SUBHEADING_PREFIX}${serializeSegments(block.segments)}`;
        case 'video':
          return block.sourceUrl;
        case 'paragraph':
          return serializeSegments(block.segments);
      }
    })
    .filter((part) => part.trim().length > 0)
    .join('\n\n');
}

/** Applique un style de bloc (normal / titre / sous-titre) aux lignes couvertes par la sélection. */
export function applyBlockStyleToSelection(
  text: string,
  selectionStart: number,
  selectionEnd: number,
  style: RichTextBlockStyle,
): { readonly value: string; readonly selectionStart: number; readonly selectionEnd: number } {
  const safeStart = Math.max(0, Math.min(selectionStart, text.length));
  const safeEnd = Math.max(safeStart, Math.min(selectionEnd, text.length));

  const lineStart = text.lastIndexOf('\n', safeStart - 1) + 1;
  const rawLineEnd = text.indexOf('\n', safeEnd);
  const lineEnd = rawLineEnd === -1 ? text.length : rawLineEnd;

  const prefix = style === 'heading' ? HEADING_PREFIX : style === 'subheading' ? SUBHEADING_PREFIX : '';
  const selectedBlock = text.slice(lineStart, lineEnd);
  const transformed = selectedBlock
    .split('\n')
    .map((line) => {
      const withoutPrefix = line.replace(/^#{2,3}\s+/, '');
      return prefix ? `${prefix}${withoutPrefix}` : withoutPrefix;
    })
    .join('\n');

  const nextValue = text.slice(0, lineStart) + transformed + text.slice(lineEnd);
  return {
    value: nextValue,
    selectionStart: lineStart,
    selectionEnd: lineStart + transformed.length,
  };
}

/** Détecte le style de bloc actif sur la ligne où se trouve le curseur. */
export function detectActiveBlockStyle(text: string, cursorPos: number): RichTextBlockStyle {
  const safePos = Math.max(0, Math.min(cursorPos, text.length));
  const lineStart = text.lastIndexOf('\n', safePos - 1) + 1;
  const rawLineEnd = text.indexOf('\n', safePos);
  const line = text.slice(lineStart, rawLineEnd === -1 ? text.length : rawLineEnd).trimStart();

  if (line.startsWith(SUBHEADING_PREFIX)) {
    return 'subheading';
  }
  if (line.startsWith(HEADING_PREFIX)) {
    return 'heading';
  }
  return 'normal';
}

/** Active ou désactive le gras (`**…**`) ou l'italique (`*…*`) sur la sélection (N6 / D4). */
export function toggleInlineStyleOnSelection(
  text: string,
  selectionStart: number,
  selectionEnd: number,
  style: RichTextInlineStyle,
): { readonly value: string; readonly selectionStart: number; readonly selectionEnd: number } {
  const safeStart = Math.max(0, Math.min(selectionStart, text.length));
  const safeEnd = Math.max(safeStart, Math.min(selectionEnd, text.length));
  const marker = style === 'bold' ? '**' : '*';
  const markerLen = marker.length;
  const selected = text.slice(safeStart, safeEnd);

  if (isWrappedByStyle(selected, style)) {
    const unwrapped = selected.slice(markerLen, selected.length - markerLen);
    const nextValue = text.slice(0, safeStart) + unwrapped + text.slice(safeEnd);
    return { value: nextValue, selectionStart: safeStart, selectionEnd: safeStart + unwrapped.length };
  }

  if (hasSurroundingStyle(text, safeStart, safeEnd, style)) {
    const nextValue =
      text.slice(0, safeStart - markerLen) + selected + text.slice(safeEnd + markerLen);
    return {
      value: nextValue,
      selectionStart: safeStart - markerLen,
      selectionEnd: safeEnd - markerLen,
    };
  }

  const wrapped = `${marker}${selected}${marker}`;
  const nextValue = text.slice(0, safeStart) + wrapped + text.slice(safeEnd);
  return {
    value: nextValue,
    selectionStart: safeStart + markerLen,
    selectionEnd: safeStart + markerLen + selected.length,
  };
}

/** Détecte si la sélection courante est en gras et/ou en italique (pour `aria-pressed`). */
export function detectActiveInlineStyles(
  text: string,
  selectionStart: number,
  selectionEnd: number,
): { readonly bold: boolean; readonly italic: boolean } {
  const safeStart = Math.max(0, Math.min(selectionStart, text.length));
  const safeEnd = Math.max(safeStart, Math.min(selectionEnd, text.length));
  const selected = text.slice(safeStart, safeEnd);

  return {
    bold: isWrappedByStyle(selected, 'bold') || hasSurroundingStyle(text, safeStart, safeEnd, 'bold'),
    italic: isWrappedByStyle(selected, 'italic') || hasSurroundingStyle(text, safeStart, safeEnd, 'italic'),
  };
}

/** Applique une couleur de la palette autorisée sur la sélection. */
export function applyColorToSelection(
  text: string,
  selectionStart: number,
  selectionEnd: number,
  color: RichTextColorCode,
): { readonly value: string; readonly selectionStart: number; readonly selectionEnd: number } {
  const safeStart = Math.max(0, Math.min(selectionStart, text.length));
  const safeEnd = Math.max(safeStart, Math.min(selectionEnd, text.length));
  const selected = text.slice(safeStart, safeEnd);
  const stripped = stripColorTags(selected);

  const replacement =
    color === 'default' || stripped.length === 0
      ? stripped
      : `{color:${color}}${stripped}{/color}`;

  const nextValue = text.slice(0, safeStart) + replacement + text.slice(safeEnd);
  return {
    value: nextValue,
    selectionStart: safeStart,
    selectionEnd: safeStart + replacement.length,
  };
}

/** Insère un lien `http(s)` (ou une vidéo YouTube sur sa propre ligne) à la position de la sélection. */
export function insertLinkAtSelection(
  text: string,
  selectionStart: number,
  selectionEnd: number,
  rawUrl: string,
  label?: string,
): { readonly value: string; readonly selectionStart: number; readonly selectionEnd: number } | null {
  const safeUrl = parseSafeHttpUrl(rawUrl.trim());
  if (!safeUrl) {
    return null;
  }

  const safeStart = Math.max(0, Math.min(selectionStart, text.length));
  const safeEnd = Math.max(safeStart, Math.min(selectionEnd, text.length));
  const selectedLabel = label?.trim() || text.slice(safeStart, safeEnd).trim();
  const isYouTube = extractRichTextYouTubeVideoId(safeUrl.href) !== null;

  let snippet: string;
  if (isYouTube) {
    const before = safeStart > 0 && !text.slice(0, safeStart).endsWith('\n\n') ? '\n\n' : '';
    const after = safeEnd < text.length && !text.slice(safeEnd).startsWith('\n\n') ? '\n\n' : '';
    snippet = `${before}${safeUrl.href}${after}`;
  } else if (selectedLabel && selectedLabel !== safeUrl.href) {
    snippet = `[${selectedLabel}](${safeUrl.href})`;
  } else {
    snippet = safeUrl.href;
  }

  const nextValue = text.slice(0, safeStart) + snippet + text.slice(safeEnd);
  const cursor = safeStart + snippet.length;
  return { value: nextValue, selectionStart: cursor, selectionEnd: cursor };
}

function parseInlineRichSegments(text: string, allowColors: boolean): RichTextSegment[] {
  const segments: RichTextSegment[] = [];
  parseStyledChunk(text, allowColors, DEFAULT_INLINE_STATE, segments);
  return segments.length > 0 ? segments : [{ kind: 'text', text, ...DEFAULT_INLINE_STATE }];
}

function parseStyledChunk(
  chunk: string,
  allowColors: boolean,
  state: InlineStyleState,
  target: RichTextSegment[],
): void {
  if (!chunk) {
    return;
  }

  const regex = new RegExp(INLINE_TOKEN_PATTERN.source, INLINE_TOKEN_PATTERN.flags);
  let cursor = 0;
  let match: RegExpExecArray | null;

  while ((match = regex.exec(chunk)) !== null) {
    const start = match.index;
    if (start > cursor) {
      appendTextSegment(target, chunk.slice(cursor, start), state);
    }

    if (match[1] !== undefined && match[2] !== undefined) {
      const code = match[1].trim().toLowerCase();
      const colorHex = allowColors && code !== 'default' ? (RICH_TEXT_COLOR_MAP[code] ?? null) : state.colorHex;
      parseStyledChunk(match[2], allowColors, { ...state, colorHex }, target);
      cursor = start + match[0].length;
    } else if (match[3] !== undefined && match[4] !== undefined) {
      const safe = parseSafeHttpUrl(match[4]);
      if (safe) {
        const linkStyle = unwrapLabelFormatting(match[3].trim(), state);
        target.push({
          kind: 'link',
          label: linkStyle.label,
          href: safe.href,
          colorHex: state.colorHex,
          bold: linkStyle.bold,
          italic: linkStyle.italic,
        });
      } else {
        appendTextSegment(target, match[0], state);
      }
      cursor = start + match[0].length;
    } else if (match[5] !== undefined) {
      parseStyledChunk(match[5], allowColors, { ...state, bold: true, italic: true }, target);
      cursor = start + match[0].length;
    } else if (match[6] !== undefined) {
      parseStyledChunk(match[6], allowColors, { ...state, bold: true }, target);
      cursor = start + match[0].length;
    } else if (match[7] !== undefined) {
      parseStyledChunk(match[7], allowColors, { ...state, italic: true }, target);
      cursor = start + match[0].length;
    } else if (match[8] !== undefined) {
      const rawUrl = match[8];
      const trailing = rawUrl.match(TRAILING_PUNCTUATION_PATTERN)?.[0] ?? '';
      const candidate = trailing ? rawUrl.slice(0, -trailing.length) : rawUrl;
      const safe = parseSafeHttpUrl(candidate);
      if (safe) {
        target.push({ kind: 'link', label: candidate, href: safe.href, ...state });
        cursor = start + candidate.length;
        regex.lastIndex = cursor;
      } else {
        appendTextSegment(target, candidate, state);
        cursor = start + candidate.length;
      }
    }
  }

  if (cursor < chunk.length) {
    appendTextSegment(target, chunk.slice(cursor), state);
  }
}

function unwrapLabelFormatting(
  label: string,
  base: InlineStyleState,
): { readonly label: string; readonly bold: boolean; readonly italic: boolean } {
  let text = label;
  let bold = base.bold;
  let italic = base.italic;

  if (text.startsWith('***') && text.endsWith('***') && text.length > 6) {
    text = text.slice(3, -3);
    bold = true;
    italic = true;
  } else if (text.startsWith('**') && text.endsWith('**') && text.length > 4) {
    text = text.slice(2, -2);
    bold = true;
  } else if (text.startsWith('*') && text.endsWith('*') && text.length > 2) {
    text = text.slice(1, -1);
    italic = true;
  }

  return { label: text, bold, italic };
}

function appendTextSegment(
  target: RichTextSegment[],
  value: string,
  state: InlineStyleState,
): void {
  if (!value) {
    return;
  }
  const previous = target[target.length - 1];
  if (
    previous?.kind === 'text' &&
    previous.colorHex === state.colorHex &&
    previous.bold === state.bold &&
    previous.italic === state.italic
  ) {
    target[target.length - 1] = { ...previous, text: previous.text + value };
    return;
  }
  target.push({ kind: 'text', text: value, ...state });
}

function extractLinkPreviews(segments: readonly RichTextSegment[]): RichTextLinkPreview[] {
  const seen = new Set<string>();
  const previews: RichTextLinkPreview[] = [];

  for (const segment of segments) {
    if (segment.kind !== 'link' || seen.has(segment.href)) {
      continue;
    }
    const parsed = parseSafeHttpUrl(segment.href);
    if (!parsed) {
      continue;
    }
    seen.add(segment.href);
    previews.push({
      href: segment.href,
      domain: parsed.hostname.replace(/^www\./i, ''),
    });
  }

  return previews;
}

function serializeSegments(segments: readonly RichTextSegment[]): string {
  const hexToCode = new Map<string, string>(
    Object.entries(RICH_TEXT_COLOR_MAP).map(([code, hex]) => [hex, code]),
  );

  return segments
    .map((segment) => {
      let base =
        segment.kind === 'link'
          ? segment.label === segment.href || `${segment.label}/` === segment.href
            ? segment.label
            : `[${segment.label}](${segment.href})`
          : segment.text;

      if (segment.bold && segment.italic) {
        base = `***${base}***`;
      } else if (segment.bold) {
        base = `**${base}**`;
      } else if (segment.italic) {
        base = `*${base}*`;
      }

      const colorCode = segment.colorHex ? hexToCode.get(segment.colorHex) : undefined;
      return colorCode && colorCode !== 'default' ? `{color:${colorCode}}${base}{/color}` : base;
    })
    .join('');
}

function isWrappedByStyle(selected: string, style: RichTextInlineStyle): boolean {
  if (style === 'bold') {
    return selected.length >= 4 && selected.startsWith('**') && selected.endsWith('**');
  }
  if (selected.length < 2 || !selected.startsWith('*') || !selected.endsWith('*')) {
    return false;
  }
  const triple = selected.length >= 6 && selected.startsWith('***') && selected.endsWith('***');
  const doubleOnly = selected.startsWith('**') && selected.endsWith('**') && !triple;
  return !doubleOnly;
}

function hasSurroundingStyle(
  text: string,
  start: number,
  end: number,
  style: RichTextInlineStyle,
): boolean {
  const before = countTrailingStars(text, start);
  const after = countLeadingStars(text, end);
  const minStars = Math.min(before, after);
  return style === 'bold' ? minStars >= 2 : minStars === 1 || minStars >= 3;
}

function countTrailingStars(text: string, index: number): number {
  let count = 0;
  for (let i = index - 1; i >= 0 && text[i] === '*' && count < 3; i--) {
    count++;
  }
  return count;
}

function countLeadingStars(text: string, index: number): number {
  let count = 0;
  for (let i = index; i < text.length && text[i] === '*' && count < 3; i++) {
    count++;
  }
  return count;
}

function stripColorTags(value: string): string {
  return value.replace(COLOR_SPAN_PATTERN, '$2');
}

function parseSafeHttpUrl(candidate: string): URL | null {
  try {
    const url = new URL(candidate);
    if ((url.protocol === 'http:' || url.protocol === 'https:') && url.hostname.length > 0) {
      return url;
    }
    return null;
  } catch {
    return null;
  }
}

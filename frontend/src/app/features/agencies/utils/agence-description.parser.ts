export type AgenceDescriptionSegment =
  | { readonly kind: 'text'; readonly text: string }
  | { readonly kind: 'link'; readonly label: string; readonly href: string };

export type AgenceDescriptionBlock =
  | { readonly kind: 'heading'; readonly text: string }
  | { readonly kind: 'paragraph'; readonly segments: readonly AgenceDescriptionSegment[] }
  | { readonly kind: 'video'; readonly videoId: string; readonly embedUrl: string };

const HEADING_PREFIX = '## ';
const YOUTUBE_VIDEO_ID_PATTERN = /^[A-Za-z0-9_-]{11}$/;
const YOUTUBE_EMBED_PREFIX = 'https://www.youtube-nocookie.com/embed/';
const YOUTUBE_EMBED_URL_PATTERN = /^https:\/\/www\.youtube-nocookie\.com\/embed\/[A-Za-z0-9_-]{11}$/;
const INLINE_URL_PATTERN = /https?:\/\/[^\s<>"]+/gi;
const TRAILING_PUNCTUATION_PATTERN = /[.,;:!?)\]]+$/;

const YOUTUBE_WATCH_HOSTS = new Set(['youtube.com', 'www.youtube.com']);
const YOUTUBE_SHORT_HOSTS = new Set(['youtu.be', 'www.youtu.be']);

/** Vérifie qu'une URL d'intégration a bien été construite sous la seule forme YouTube nocookie autorisée. */
export function isAllowedYouTubeEmbedUrl(url: string): boolean {
  return YOUTUBE_EMBED_URL_PATTERN.test(url);
}

/**
 * Extrait un identifiant YouTube valide (11 caractères `[A-Za-z0-9_-]`) uniquement si la ligne entière
 * correspond à `youtube.com/watch?v=ID` ou `youtu.be/ID`. Retourne `null` pour toute autre forme.
 */
export function extractYouTubeVideoId(line: string): string | null {
  const trimmed = line.trim();
  if (!trimmed || /\s/.test(trimmed)) {
    return null;
  }

  const parsed = parseSafeHttpUrl(trimmed);
  if (!parsed) {
    return null;
  }

  const host = parsed.hostname.toLowerCase();
  if (YOUTUBE_WATCH_HOSTS.has(host) && parsed.pathname === '/watch') {
    const id = parsed.searchParams.get('v') ?? '';
    return YOUTUBE_VIDEO_ID_PATTERN.test(id) ? id : null;
  }

  if (YOUTUBE_SHORT_HOSTS.has(host)) {
    const segment = parsed.pathname.replace(/^\/+/, '');
    if (!segment.includes('/') && YOUTUBE_VIDEO_ID_PATTERN.test(segment)) {
      return segment;
    }
  }

  return null;
}

/**
 * Transforme une description d'agence en texte brut en blocs structurés (titres `## `,
 * paragraphes séparés par une ligne vide, liens `http(s)` et vidéos YouTube seules sur leur ligne).
 * Aucun HTML n'est interprété : tout balisage saisi reste du texte brut.
 */
export function parseAgenceDescription(raw: string): AgenceDescriptionBlock[] {
  const normalized = raw.replace(/\r\n?/g, '\n');
  const lines = normalized.split('\n');
  const blocks: AgenceDescriptionBlock[] = [];
  let paragraphLines: string[] = [];

  const flushParagraph = (): void => {
    if (paragraphLines.length === 0) {
      return;
    }
    blocks.push({
      kind: 'paragraph',
      segments: parseInlineSegments(paragraphLines.join(' ')),
    });
    paragraphLines = [];
  };

  for (const line of lines) {
    const trimmed = line.trim();
    if (!trimmed) {
      flushParagraph();
      continue;
    }

    if (trimmed.startsWith(HEADING_PREFIX)) {
      const headingText = trimmed.slice(HEADING_PREFIX.length).trim();
      if (headingText) {
        flushParagraph();
        blocks.push({ kind: 'heading', text: headingText });
        continue;
      }
    }

    const videoId = extractYouTubeVideoId(trimmed);
    if (videoId) {
      flushParagraph();
      blocks.push({
        kind: 'video',
        videoId,
        embedUrl: `${YOUTUBE_EMBED_PREFIX}${videoId}`,
      });
      continue;
    }

    paragraphLines.push(trimmed);
  }

  flushParagraph();
  return blocks;
}

/** Découpe un paragraphe en segments texte et liens `http(s)` valides. */
export function parseInlineSegments(text: string): AgenceDescriptionSegment[] {
  const segments: AgenceDescriptionSegment[] = [];
  let cursor = 0;

  INLINE_URL_PATTERN.lastIndex = 0;
  let match: RegExpExecArray | null;
  while ((match = INLINE_URL_PATTERN.exec(text)) !== null) {
    const start = match.index;
    const rawMatch = match[0];
    const trailing = rawMatch.match(TRAILING_PUNCTUATION_PATTERN)?.[0] ?? '';
    const candidate = trailing ? rawMatch.slice(0, -trailing.length) : rawMatch;
    const end = start + candidate.length;

    if (start > cursor) {
      appendText(segments, text.slice(cursor, start));
    }

    const safeUrl = parseSafeHttpUrl(candidate);
    if (safeUrl) {
      segments.push({ kind: 'link', label: candidate, href: safeUrl.href });
    } else {
      appendText(segments, candidate);
    }

    cursor = end;
  }

  if (cursor < text.length) {
    appendText(segments, text.slice(cursor));
  }

  return segments.length > 0 ? segments : [{ kind: 'text', text }];
}

function appendText(segments: AgenceDescriptionSegment[], value: string): void {
  if (!value) {
    return;
  }
  const previous = segments[segments.length - 1];
  if (previous?.kind === 'text') {
    segments[segments.length - 1] = { kind: 'text', text: previous.text + value };
    return;
  }
  segments.push({ kind: 'text', text: value });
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

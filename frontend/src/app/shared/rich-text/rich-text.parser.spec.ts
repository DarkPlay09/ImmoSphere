import { RICH_TEXT_COLORS } from './rich-text.model';
import {
  applyBlockStyleToSelection,
  applyColorToSelection,
  extractRichTextYouTubeVideoId,
  insertLinkAtSelection,
  isAllowedRichTextYouTubeEmbedUrl,
  parseRichText,
  sanitizeRichText,
  serializeRichTextBlocks,
} from './rich-text.parser';

describe('rich-text.parser (M6)', () => {
  it('détecte les 3 formes autorisées de lien YouTube (watch, youtu.be, shorts)', () => {
    expect(extractRichTextYouTubeVideoId('https://www.youtube.com/watch?v=dQw4w9WgXcQ')).toBe(
      'dQw4w9WgXcQ',
    );
    expect(extractRichTextYouTubeVideoId('https://youtu.be/dQw4w9WgXcQ')).toBe('dQw4w9WgXcQ');
    expect(extractRichTextYouTubeVideoId('https://www.youtube.com/shorts/dQw4w9WgXcQ')).toBe(
      'dQw4w9WgXcQ',
    );
    expect(extractRichTextYouTubeVideoId('https://evil.example.com/watch?v=dQw4w9WgXcQ')).toBeNull();
    expect(isAllowedRichTextYouTubeEmbedUrl('https://www.youtube-nocookie.com/embed/dQw4w9WgXcQ')).toBe(
      true,
    );
  });

  it('assure la rétrocompatibilité et l’aller-retour avec une description G3 existante', () => {
    const legacy =
      '## Notre agence\n\n### Équipe locale\n\nVisitez https://immosphere.be pour en savoir plus.\n\nhttps://www.youtube.com/watch?v=dQw4w9WgXcQ';

    const blocks = parseRichText(legacy, false);
    expect(blocks.map((b) => b.kind)).toEqual(['heading', 'subheading', 'paragraph', 'video']);
    expect(blocks[2].kind === 'paragraph' ? blocks[2].linkPreviews[0].domain : null).toBe(
      'immosphere.be',
    );
    expect(serializeRichTextBlocks(blocks)).toBe(
      '## Notre agence\n\n### Équipe locale\n\nVisitez https://immosphere.be pour en savoir plus.\n\nhttps://www.youtube.com/watch?v=dQw4w9WgXcQ',
    );
  });

  it('neutralise <script>, javascript:, balises HTML et attributs on*=', () => {
    const xss =
      '## Titre\n\n<script>alert(1)</script><img src=x onerror=alert(2)>Cliquez javascript:alert(3) onclick=evil()';

    const sanitized = sanitizeRichText(xss, true);
    expect(sanitized).not.toContain('<script');
    expect(sanitized).not.toContain('alert(1)');
    expect(sanitized).not.toContain('<img');
    expect(sanitized).not.toContain('javascript:');
    expect(sanitized).not.toContain('onclick=');
    expect(insertLinkAtSelection('', 0, 0, 'javascript:alert(1)')).toBeNull();
  });

  it('applique la palette de 10 couleurs uniquement quand allowColors=true et ignore les couleurs inconnues', () => {
    expect(RICH_TEXT_COLORS).toHaveLength(10);

    const colored = applyColorToSelection('Texte important', 6, 15, 'primary');
    expect(colored.value).toBe('Texte {color:primary}important{/color}');

    const forTerms = parseRichText(colored.value + ' {color:neon}x{/color}', true);
    expect(forTerms[0].kind).toBe('paragraph');
    if (forTerms[0].kind === 'paragraph') {
      expect(forTerms[0].segments.some((s) => s.colorHex === '#521453')).toBe(true);
      expect(forTerms[0].segments.some((s) => s.kind === 'text' && s.text.includes('neon'))).toBe(false);
    }

    const forAgency = parseRichText(colored.value, false);
    if (forAgency[0].kind === 'paragraph') {
      expect(forAgency[0].segments.every((s) => s.colorHex === null)).toBe(true);
    }
  });

  it('bascule une ligne entre Normal, Titre et Sous-titre', () => {
    const h = applyBlockStyleToSelection('Mon titre', 0, 9, 'heading');
    expect(h.value).toBe('## Mon titre');

    const sub = applyBlockStyleToSelection(h.value, 0, h.value.length, 'subheading');
    expect(sub.value).toBe('### Mon titre');

    const norm = applyBlockStyleToSelection(sub.value, 0, sub.value.length, 'normal');
    expect(norm.value).toBe('Mon titre');
  });
});

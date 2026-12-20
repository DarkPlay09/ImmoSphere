import {
  extractYouTubeVideoId,
  isAllowedYouTubeEmbedUrl,
  parseAgenceDescription,
  parseInlineSegments,
} from './agence-description.parser';

describe('agence-description.parser', () => {
  it('découpe les titres ## et les paragraphes séparés par une ligne vide', () => {
    const blocks = parseAgenceDescription(
      '## Notre approche\r\n\r\nPremière ligne\r\ndeuxième ligne.\r\n\r\nSecond paragraphe.',
    );

    expect(blocks).toEqual([
      { kind: 'heading', text: 'Notre approche' },
      { kind: 'paragraph', segments: [{ kind: 'text', text: 'Première ligne deuxième ligne.' }] },
      { kind: 'paragraph', segments: [{ kind: 'text', text: 'Second paragraphe.' }] },
    ]);
  });

  it('détecte les liens http(s) dans un paragraphe sans inclure la ponctuation finale', () => {
    const segments = parseInlineSegments('Consultez https://immo-meuse.be/contact, ou http://example.org.');

    expect(segments).toEqual([
      { kind: 'text', text: 'Consultez ' },
      { kind: 'link', label: 'https://immo-meuse.be/contact', href: 'https://immo-meuse.be/contact' },
      { kind: 'text', text: ', ou ' },
      { kind: 'link', label: 'http://example.org', href: 'http://example.org/' },
      { kind: 'text', text: '.' },
    ]);
  });

  it('transforme un lien YouTube valide seul sur sa ligne en bloc vidéo nocookie', () => {
    const blocks = parseAgenceDescription(
      [
        'Présentation :',
        'https://www.youtube.com/watch?v=dQw4w9WgXcQ&t=12s',
        'https://youtu.be/Ab_Cd-12345',
      ].join('\n'),
    );

    expect(blocks).toEqual([
      { kind: 'paragraph', segments: [{ kind: 'text', text: 'Présentation :' }] },
      {
        kind: 'video',
        videoId: 'dQw4w9WgXcQ',
        embedUrl: 'https://www.youtube-nocookie.com/embed/dQw4w9WgXcQ',
      },
      {
        kind: 'video',
        videoId: 'Ab_Cd-12345',
        embedUrl: 'https://www.youtube-nocookie.com/embed/Ab_Cd-12345',
      },
    ]);
  });

  it('rejette les liens YouTube invalides, non isolés ou de domaines tiers', () => {
    expect(extractYouTubeVideoId('https://www.youtube.com/watch?v=tropcourt')).toBeNull();
    expect(extractYouTubeVideoId('https://www.youtube.com/watch?v=trop_long_123')).toBeNull();
    expect(extractYouTubeVideoId('https://www.youtube.com/watch?v=abc$efghijk')).toBeNull();
    expect(extractYouTubeVideoId('https://youtube.com/embed/dQw4w9WgXcQ')).toBeNull();
    expect(extractYouTubeVideoId('https://evil-youtube.com/watch?v=dQw4w9WgXcQ')).toBeNull();
    expect(extractYouTubeVideoId('Voir https://youtu.be/dQw4w9WgXcQ maintenant')).toBeNull();

    // Un lien YouTube invalide reste un simple lien texte dans un paragraphe.
    const blocks = parseAgenceDescription('https://www.youtube.com/watch?v=invalide');
    expect(blocks).toEqual([
      {
        kind: 'paragraph',
        segments: [
          {
            kind: 'link',
            label: 'https://www.youtube.com/watch?v=invalide',
            href: 'https://www.youtube.com/watch?v=invalide',
          },
        ],
      },
    ]);
  });

  it('conserve les balises HTML et les schémas dangereux comme du simple texte', () => {
    const raw = '<script>alert(1)</script>\n\n<img src=x onerror=alert(1)> javascript:alert(2)';
    const blocks = parseAgenceDescription(raw);

    expect(blocks).toEqual([
      { kind: 'paragraph', segments: [{ kind: 'text', text: '<script>alert(1)</script>' }] },
      { kind: 'paragraph', segments: [{ kind: 'text', text: '<img src=x onerror=alert(1)> javascript:alert(2)' }] },
    ]);
  });

  it('valide strictement les URLs nocookie autorisées pour iframe', () => {
    expect(isAllowedYouTubeEmbedUrl('https://www.youtube-nocookie.com/embed/dQw4w9WgXcQ')).toBe(true);
    expect(isAllowedYouTubeEmbedUrl('https://www.youtube.com/embed/dQw4w9WgXcQ')).toBe(false);
    expect(isAllowedYouTubeEmbedUrl('javascript:alert(1)')).toBe(false);
  });
});

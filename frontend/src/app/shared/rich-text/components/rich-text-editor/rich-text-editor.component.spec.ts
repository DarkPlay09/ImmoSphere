import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';

import { RichTextEditorComponent } from './rich-text-editor.component';

describe('RichTextEditorComponent', () => {
  let fixture: ComponentFixture<RichTextEditorComponent>;

  const el = (): HTMLElement => fixture.nativeElement as HTMLElement;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [RichTextEditorComponent],
      providers: [provideTranslateService()],
    }).compileComponents();

    fixture = TestBed.createComponent(RichTextEditorComponent);
    fixture.componentRef.setInput(
      'value',
      '## Bienvenue\n\nhttps://www.youtube.com/shorts/dQw4w9WgXcQ\n\nhttps://immosphere.be',
    );
    fixture.detectChanges();
  });

  it('masque le bouton de palette quand allowColors=false et l’affiche quand allowColors=true', () => {
    expect(el().textContent).not.toContain('richText.editor.color');

    fixture.componentRef.setInput('allowColors', true);
    fixture.detectChanges();

    expect(el().textContent).toContain('richText.editor.color');
  });

  it('affiche les aperçus YouTube (vignette) et carte de lien externe en direct', () => {
    const thumb = el().querySelector<HTMLImageElement>('.rich-text-display__video-thumb');
    expect(thumb?.getAttribute('src')).toBe('https://i.ytimg.com/vi/dQw4w9WgXcQ/hqdefault.jpg');

    const linkCard = el().querySelector<HTMLAnchorElement>('.rich-text-display__link-card');
    expect(linkCard?.getAttribute('href')).toBe('https://immosphere.be/');
    expect(linkCard?.getAttribute('rel')).toBe('noopener noreferrer');
  });

  it('expose aria-pressed sur les boutons de style (dont gras et italique) et rend strong/em en direct', () => {
    const tools = Array.from(el().querySelectorAll<HTMLButtonElement>('.rich-editor__tool'));
    expect(tools.length).toBeGreaterThanOrEqual(6);
    expect(tools[0].getAttribute('aria-pressed')).toBe('true');

    const boldBtn = tools.find((btn) => btn.textContent?.includes('richText.editor.bold'));
    const italicBtn = tools.find((btn) => btn.textContent?.includes('richText.editor.italic'));
    expect(boldBtn?.getAttribute('aria-pressed')).toBe('false');
    expect(italicBtn?.getAttribute('aria-pressed')).toBe('false');

    fixture.componentRef.setInput('value', 'Texte **gras** et *italique*.');
    fixture.detectChanges();
    expect(el().querySelector('strong.rich-text-display__bold')?.textContent).toBe('gras');
    expect(el().querySelector('em.rich-text-display__italic')?.textContent).toBe('italique');
  });
});

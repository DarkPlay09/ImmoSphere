import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';

import { MOCK_AGENCES } from '../../data/agences.mock';
import { Agence } from '../../models/agence.model';
import { AgenceAboutComponent } from './agence-about.component';

describe('AgenceAboutComponent', () => {
  const render = async (agence: Agence): Promise<HTMLElement> => {
    await TestBed.configureTestingModule({
      imports: [AgenceAboutComponent],
      providers: [provideTranslateService()],
    }).compileComponents();

    const fixture: ComponentFixture<AgenceAboutComponent> = TestBed.createComponent(AgenceAboutComponent);
    fixture.componentRef.setInput('agence', agence);
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  };

  it('rend les titres, paragraphes, liens sécurisés et vidéos YouTube intégrées', async () => {
    await TestBed.configureTestingModule({
      imports: [AgenceAboutComponent],
      providers: [provideTranslateService()],
    }).compileComponents();

    const fixture: ComponentFixture<AgenceAboutComponent> = TestBed.createComponent(AgenceAboutComponent);
    fixture.componentRef.setInput('agence', {
      ...MOCK_AGENCES[0]!,
      about: undefined,
      description: [
        '## Notre savoir-faire',
        '',
        'Visitez https://horizon-immo.be pour en savoir plus.',
        '',
        'https://youtu.be/dQw4w9WgXcQ',
      ].join('\n'),
    });
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;

    expect(element.querySelector('.rich-text-display__heading')?.textContent?.trim()).toBe('Notre savoir-faire');

    const link = element.querySelector<HTMLAnchorElement>('.rich-text-display__link')!;
    expect(link).not.toBeNull();
    expect(link.getAttribute('href')).toBe('https://horizon-immo.be/');
    expect(link.getAttribute('rel')).toBe('noopener noreferrer');
    expect(link.getAttribute('target')).toBe('_blank');

    const linkCard = element.querySelector<HTMLAnchorElement>('.rich-text-display__link-card');
    expect(linkCard).not.toBeNull();
    expect(linkCard?.getAttribute('rel')).toBe('noopener noreferrer');

    const videoButton = element.querySelector<HTMLButtonElement>('.rich-text-display__video-card')!;
    expect(videoButton).not.toBeNull();
    videoButton.click();
    fixture.detectChanges();

    const iframe = element.querySelector<HTMLIFrameElement>('.rich-text-display__video-frame')!;
    expect(iframe).not.toBeNull();
    expect(iframe.getAttribute('src')).toBe('https://www.youtube-nocookie.com/embed/dQw4w9WgXcQ?autoplay=1');
  });

  it('neutralise les balises HTML dangereuses sans jamais les exécuter', async () => {
    const element = await render({
      ...MOCK_AGENCES[0]!,
      about: undefined,
      description: 'Texte sûr <script>alert("xss")</script>\n\n<img src="x" onerror="alert(1)">',
    });

    expect(element.querySelector('script')).toBeNull();
    expect(element.querySelector('img')).toBeNull();
    expect(element.querySelector('iframe')).toBeNull();
    expect(element.textContent).toContain('Texte sûr');
    expect(element.textContent).not.toContain('alert(');
  });
});

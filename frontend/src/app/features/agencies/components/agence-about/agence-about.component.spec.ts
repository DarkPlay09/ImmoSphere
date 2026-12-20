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
    const element = await render({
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

    expect(element.querySelector('.agence-about__subheading')?.textContent?.trim()).toBe('Notre savoir-faire');

    const link = element.querySelector<HTMLAnchorElement>('.agence-about__link')!;
    expect(link).not.toBeNull();
    expect(link.getAttribute('href')).toBe('https://horizon-immo.be/');
    expect(link.getAttribute('rel')).toBe('noopener noreferrer');
    expect(link.getAttribute('target')).toBe('_blank');

    const iframe = element.querySelector<HTMLIFrameElement>('.agence-about__video-frame')!;
    expect(iframe).not.toBeNull();
    expect(iframe.getAttribute('src')).toBe('https://www.youtube-nocookie.com/embed/dQw4w9WgXcQ');
  });

  it('affiche les balises HTML saisies comme du texte sans jamais les exécuter', async () => {
    const element = await render({
      ...MOCK_AGENCES[0]!,
      about: undefined,
      description: '<script>alert("xss")</script>\n\n<img src="x" onerror="alert(1)">',
    });

    expect(element.querySelector('script')).toBeNull();
    expect(element.querySelector('img')).toBeNull();
    expect(element.querySelector('iframe')).toBeNull();
    expect(element.querySelector('.agence-about__text')?.textContent).toContain('<script>alert("xss")</script>');
    expect(element.querySelector('.agence-about__text')?.textContent).toContain('<img src="x" onerror="alert(1)">');
  });
});

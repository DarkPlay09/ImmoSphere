import { ComponentFixture, TestBed } from '@angular/core/testing';
import { TranslateService, provideTranslateService } from '@ngx-translate/core';

import { Avis } from '../../models/avis.model';
import { AvisCardComponent } from './avis-card.component';

describe('AvisCardComponent', () => {
  let fixture: ComponentFixture<AvisCardComponent>;
  let translate: TranslateService;

  const avis: Avis = {
    id: 42,
    authorName: 'Jean-Marc V.',
    rating: 4,
    comment: 'Estimation juste et vente conclue rapidement.',
    publishedAt: '2026-09-15T09:30:00Z',
  };

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const text = (selector: string): string | undefined => element().querySelector(selector)?.textContent?.trim();
  const reportButton = (): HTMLButtonElement => element().querySelector<HTMLButtonElement>('.avis-card__report')!;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AvisCardComponent],
      providers: [provideTranslateService()],
    }).compileComponents();

    translate = TestBed.inject(TranslateService);
    translate.setTranslation('fr', {
      avis: { card: { comment: '« {{comment}} »', reportSoon: 'Bientôt disponible' } },
    });
    translate.setTranslation('en', { avis: { card: { comment: '“{{comment}}”' } } });
    translate.use('fr');

    fixture = TestBed.createComponent(AvisCardComponent);
    fixture.componentRef.setInput('avis', avis);
    fixture.detectChanges();
  });

  it('présente l’avis dans un article nommé par son auteur', () => {
    const article = element().querySelector('article.avis-card')!;
    const labelledBy = article.getAttribute('aria-labelledby')!;

    expect(element().querySelector(`#${labelledBy}`)?.textContent?.trim()).toBe('Jean-Marc V.');
  });

  it('affiche les initiales de l’auteur dans une pastille décorative', () => {
    const avatar = element().querySelector('.avis-card__avatar')!;

    expect(avatar.textContent?.trim()).toBe('JV');
    expect(avatar.getAttribute('aria-hidden')).toBe('true');
  });

  it('affiche le mois de publication selon la langue, avec la date complète dans `datetime`', () => {
    const time = element().querySelector('time.avis-card__date')!;

    expect(time.getAttribute('datetime')).toBe('2026-09-15T09:30:00Z');
    expect(time.textContent?.trim()).toBe('septembre 2026');

    translate.use('en');
    fixture.detectChanges();

    expect(time.textContent?.trim()).toBe('September 2026');
  });

  it('affiche la note de l’avis en étoiles', () => {
    const filled = element().querySelectorAll('.avis-stars__star--filled');

    expect(element().querySelectorAll('.avis-stars__star')).toHaveLength(5);
    expect(filled).toHaveLength(4);
  });

  it('affiche le commentaire tel quel, entre les guillemets de la langue', () => {
    expect(text('.avis-card__comment')).toBe('« Estimation juste et vente conclue rapidement. »');

    translate.use('en');
    fixture.detectChanges();

    expect(text('.avis-card__comment')).toBe('“Estimation juste et vente conclue rapidement.”');
  });

  it('montre un bouton « Signaler » visible mais inactif, toujours atteignable au clavier', () => {
    const button = reportButton();

    expect(button.type).toBe('button');
    expect(button.getAttribute('aria-disabled')).toBe('true');
    expect(button.disabled).toBe(false);
    expect(button.textContent).toContain('avis.card.report');
  });

  it('explique que le signalement sera bientôt disponible (infobulle et description accessible)', () => {
    const button = reportButton();
    const descriptionId = button.getAttribute('aria-describedby')!;

    expect(button.getAttribute('title')).toBe('Bientôt disponible');
    expect(element().querySelector(`#${descriptionId}`)?.textContent?.trim()).toBe('Bientôt disponible');
  });

  it('donne des identifiants uniques à chaque carte', () => {
    const other = TestBed.createComponent(AvisCardComponent);
    other.componentRef.setInput('avis', { ...avis, id: 43 });
    other.detectChanges();

    const otherArticle = (other.nativeElement as HTMLElement).querySelector('article')!;
    expect(otherArticle.getAttribute('aria-labelledby')).not.toBe(
      element().querySelector('article')!.getAttribute('aria-labelledby'),
    );
  });
});

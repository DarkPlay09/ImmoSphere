import { ComponentFixture, TestBed } from '@angular/core/testing';
import { TranslateService, provideTranslateService } from '@ngx-translate/core';

import { Avis } from '../../models/avis.model';
import { AvisListComponent } from './avis-list.component';

describe('AvisListComponent', () => {
  let fixture: ComponentFixture<AvisListComponent>;
  let loadMoreCount: number;

  const review = (id: number): Avis => ({
    id,
    authorName: `Auteur ${id}`,
    rating: 5,
    comment: `Avis ${id}`,
    publishedAt: '2026-09-15T09:30:00Z',
  });

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const loadMoreButton = (): HTMLButtonElement | null => element().querySelector('.avis-list__more');
  const retryButton = (): HTMLButtonElement | null => element().querySelector('.avis-list__retry');

  const render = (inputs: Partial<{
    reviews: Avis[];
    reviewCount: number;
    hasMore: boolean;
    loadingMore: boolean;
    loadMoreError: boolean;
  }>): void => {
    Object.entries(inputs).forEach(([name, value]) => fixture.componentRef.setInput(name, value));
    fixture.detectChanges();
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AvisListComponent],
      providers: [provideTranslateService()],
    }).compileComponents();

    const translate = TestBed.inject(TranslateService);
    translate.setTranslation('fr', {
      avis: { list: { shown: '{{shown}} avis affichés sur {{total}}', shownOne: '1 avis affiché sur 1' } },
    });
    translate.use('fr');

    fixture = TestBed.createComponent(AvisListComponent);
    loadMoreCount = 0;
    fixture.componentInstance.loadMore.subscribe(() => loadMoreCount++);
    render({ reviews: [review(3), review(2)], reviewCount: 12, hasMore: true });
  });

  it('affiche une carte par avis, dans l’ordre reçu, au sein d’une liste', () => {
    const items = element().querySelectorAll('ul.avis-list__items > li app-avis-card');

    expect(items).toHaveLength(2);
    expect([...items].map((item) => item.querySelector('.avis-card__author')?.textContent?.trim())).toEqual([
      'Auteur 3',
      'Auteur 2',
    ]);
  });

  it('annonce le nombre d’avis affichés dans une zone `aria-live`', () => {
    const status = element().querySelector('.avis-list__status')!;

    expect(status.getAttribute('aria-live')).toBe('polite');
    expect(status.textContent?.trim()).toBe('2 avis affichés sur 12');
  });

  it('accorde l’annonce au singulier pour un seul avis', () => {
    render({ reviews: [review(1)], reviewCount: 1, hasMore: false });

    expect(element().querySelector('.avis-list__status')?.textContent?.trim()).toBe('1 avis affiché sur 1');
  });

  it('propose « Voir plus d’avis » avec un vrai bouton quand il reste des avis', () => {
    const button = loadMoreButton()!;

    expect(button.type).toBe('button');
    expect(button.textContent).toContain('avis.list.loadMore');

    button.click();

    expect(loadMoreCount).toBe(1);
  });

  it('masque « Voir plus d’avis » sur la dernière page', () => {
    render({ hasMore: false });

    expect(loadMoreButton()).toBeNull();
  });

  it('pendant le chargement, garde le bouton focalisable, l’indique et ignore les nouveaux clics', () => {
    render({ loadingMore: true });
    const button = loadMoreButton()!;

    expect(button.disabled).toBe(false);
    expect(button.getAttribute('aria-disabled')).toBe('true');
    expect(button.textContent).toContain('avis.list.loadingMore');
    expect(element().querySelector('.avis-list')?.getAttribute('aria-busy')).toBe('true');

    button.click();
    button.click();

    expect(loadMoreCount).toBe(0);
  });

  describe('si la page suivante ne se charge pas', () => {
    beforeEach(() => {
      render({ loadMoreError: true });
    });

    it('garde les avis déjà affichés', () => {
      expect(element().querySelectorAll('app-avis-card')).toHaveLength(2);
    });

    it('affiche un message d’erreur et « Réessayer » à la place de « Voir plus d’avis »', () => {
      const alert = element().querySelector('.avis-list__error')!;

      expect(alert.getAttribute('role')).toBe('alert');
      expect(alert.textContent).toContain('avis.list.loadMoreError');
      expect(retryButton()?.textContent).toContain('avis.list.retry');
      expect(loadMoreButton()).toBeNull();
    });

    it('relance le chargement de la page suivante avec « Réessayer »', () => {
      retryButton()!.click();

      expect(loadMoreCount).toBe(1);
    });
  });

  describe('sans avis', () => {
    beforeEach(() => {
      render({ reviews: [], reviewCount: 0, hasMore: false });
    });

    it('affiche un message approprié', () => {
      expect(element().querySelector('.avis-list__empty')?.textContent?.trim()).toBe('avis.list.empty');
    });

    it('n’affiche ni liste, ni compteur, ni bouton', () => {
      expect(element().querySelector('.avis-list__items')).toBeNull();
      expect(element().querySelector('.avis-list__status')?.textContent?.trim()).toBe('');
      expect(loadMoreButton()).toBeNull();
    });
  });
});

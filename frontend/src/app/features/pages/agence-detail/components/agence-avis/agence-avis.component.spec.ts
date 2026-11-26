import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';
import { NEVER, Observable, of, throwError } from 'rxjs';

import { buildAvisPage } from '../../../../../shared/avis/data/avis-mock-page';
import { MOCK_AGENCE_ID_WITH_REVIEWS, MOCK_AVIS_BY_AGENCE } from '../../../../../shared/avis/data/avis.mock';
import { AvisPage } from '../../../../../shared/avis/models/avis.model';
import { AvisAgenceStore } from '../../../../../shared/avis/services/avis-agence.store';
import { AvisService } from '../../../../../shared/avis/services/avis.service';
import { AgenceAvisComponent } from './agence-avis.component';

describe('AgenceAvisComponent', () => {
  let fixture: ComponentFixture<AgenceAvisComponent>;
  let requestedPages: number[];
  let respond: (page: number) => Observable<AvisPage>;

  const reviews = MOCK_AVIS_BY_AGENCE[MOCK_AGENCE_ID_WITH_REVIEWS]!;
  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;

  const render = async (): Promise<void> => {
    await TestBed.configureTestingModule({
      imports: [AgenceAvisComponent],
      providers: [
        provideTranslateService(),
        AvisAgenceStore,
        {
          provide: AvisService,
          useValue: {
            getByAgence: (_agenceId: number, page = 1) => {
              requestedPages.push(page);
              return respond(page);
            },
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(AgenceAvisComponent);
    TestBed.inject(AvisAgenceStore).load(MOCK_AGENCE_ID_WITH_REVIEWS);
    fixture.detectChanges();
  };

  beforeEach(() => {
    requestedPages = [];
    respond = (page) => of(buildAvisPage(reviews, page, 10));
  });

  it('présente la section avec son titre de niveau 2', async () => {
    await render();
    const section = element().querySelector('section.agence-avis')!;
    const title = element().querySelector('h2#agence-avis-title');

    expect(section.getAttribute('aria-labelledby')).toBe('agence-avis-title');
    expect(title?.textContent?.trim()).toBe('avis.section.title');
    expect(element().querySelector('.agence-avis__subtitle')?.textContent?.trim()).toBe('avis.section.subtitle');
  });

  it('affiche un message de chargement tant que la première page n’est pas reçue', async () => {
    respond = () => NEVER;
    await render();

    const status = element().querySelector('.agence-avis__status')!;
    expect(status.textContent?.trim()).toBe('avis.section.loading');
    expect(status.getAttribute('aria-live')).toBe('polite');
    expect(element().querySelector('app-avis-summary')).toBeNull();
  });

  it('affiche le résumé et la première page d’avis une fois chargés', async () => {
    await render();

    expect(element().querySelector('.avis-summary__average')?.textContent?.trim()).toBe('4,3');
    expect(element().querySelectorAll('app-avis-card')).toHaveLength(10);
  });

  it('charge et ajoute la page suivante avec « Voir plus d’avis »', async () => {
    await render();

    element().querySelector<HTMLButtonElement>('.avis-list__more')!.click();
    fixture.detectChanges();

    expect(requestedPages).toEqual([1, 2]);
    expect(element().querySelectorAll('app-avis-card')).toHaveLength(12);
    expect(element().querySelector('.avis-list__more')).toBeNull();
  });

  it('affiche une erreur claire et « Réessayer » si les avis ne se chargent pas', async () => {
    respond = () => throwError(() => new Error('réseau'));
    await render();

    const alert = element().querySelector('.agence-avis__error')!;
    expect(alert.getAttribute('role')).toBe('alert');
    expect(alert.textContent).toContain('avis.section.loadError');
    expect(element().querySelector('app-avis-list')).toBeNull();

    respond = (page) => of(buildAvisPage(reviews, page, 10));
    element().querySelector<HTMLButtonElement>('.agence-avis__retry')!.click();
    fixture.detectChanges();

    expect(requestedPages).toEqual([1, 1]);
    expect(element().querySelector('.agence-avis__error')).toBeNull();
    expect(element().querySelectorAll('app-avis-card')).toHaveLength(10);
  });

  it('affiche l’état sans note et le message sans avis pour une agence sans avis', async () => {
    respond = (page) => of(buildAvisPage([], page, 10));
    await render();

    expect(element().querySelector('.avis-summary__no-rating')).not.toBeNull();
    expect(element().querySelector('.avis-list__empty')).not.toBeNull();
  });
});

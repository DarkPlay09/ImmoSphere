import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Route, provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { Observable, Subject, of, throwError } from 'rxjs';

import { routes } from '../../../../app.routes';
import { MesAvisService } from '../../data-access/mes-avis.service';
import { buildAchat, buildAvis } from '../../data/achat-avis.mock';
import { AchatAvis, AvisVente, PublierAvisRequest } from '../../models/achat-avis.model';
import { MesAvisPageComponent } from './mes-avis-page.component';

/** API en mémoire : publier et supprimer modifient les achats renvoyés au rechargement suivant. */
class FakeMesAvisService {
  achats: AchatAvis[] = [];
  loadError: unknown = null;
  actionError: unknown = null;
  /** Réponse retenue pour simuler un envoi en cours. */
  pendingResponse: Subject<AvisVente> | null = null;
  readonly getMesAchats = vi.fn(() =>
    this.loadError ? throwError(() => this.loadError) : of(this.achats.map((achat) => ({ ...achat }))),
  );
  readonly publier = vi.fn((venteId: number, request: PublierAvisRequest): Observable<AvisVente> => {
    if (this.pendingResponse) {
      return this.pendingResponse;
    }
    if (this.actionError) {
      return throwError(() => this.actionError);
    }
    const avis = buildAvis({ id: venteId * 100, ...request });
    this.setReview(venteId, avis);
    return of(avis);
  });
  readonly supprimer = vi.fn((venteId: number): Observable<void> => {
    this.setReview(venteId, null);
    return of(undefined);
  });

  private setReview(venteId: number, review: AvisVente | null): void {
    this.achats = this.achats.map((achat) => (achat.venteId === venteId ? { ...achat, review } : achat));
  }
}

describe('MesAvisPageComponent', () => {
  let fixture: ComponentFixture<MesAvisPageComponent>;
  let api: FakeMesAvisService;

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const all = (selector: string): HTMLElement[] => Array.from(element().querySelectorAll<HTMLElement>(selector));
  const text = (selector: string): string[] => all(selector).map((node) => node.textContent?.trim() ?? '');

  const render = async (): Promise<void> => {
    await TestBed.configureTestingModule({
      imports: [MesAvisPageComponent],
      providers: [provideTranslateService(), provideRouter([]), { provide: MesAvisService, useValue: api }],
    }).compileComponents();

    fixture = TestBed.createComponent(MesAvisPageComponent);
    fixture.detectChanges();
    await fixture.whenStable();
  };

  /** Ouvre le formulaire de la vignette, le remplit (4 étoiles) et clique sur « Publier ». */
  const publish = (comment: string): void => {
    all('.achat-card__toggle')[0]!.click();
    fixture.detectChanges();
    const textarea = element().querySelector('textarea')!;
    textarea.value = comment;
    textarea.dispatchEvent(new Event('input'));
    const select = element().querySelector('select')!;
    select.selectedIndex = 4;
    select.dispatchEvent(new Event('change'));
    fixture.detectChanges();
    element().querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    fixture.detectChanges();
  };

  beforeEach(() => {
    api = new FakeMesAvisService();
    api.achats = [
      buildAchat(3, { bien: { id: 6, title: 'Maison à Seraing', city: 'Seraing', imageUrl: null } }),
      buildAchat(1, {
        bien: { id: 1, title: 'Maison à Liège', city: 'Liège', imageUrl: null },
        review: buildAvis({ rating: 5, comment: 'Vente parfaite.' }),
      }),
    ];
  });

  // US 13.1 : l'utilisateur connecté accède à la rubrique « Avis » de son espace personnel.
  it('est accessible par la route lazy /account/reviews de l’espace personnel', async () => {
    const layout = routes.find((route) => route.path === 'account');
    const route = layout?.children?.find((child: Route) => child.path === 'reviews');

    expect(await route?.loadComponent?.()).toBe(MesAvisPageComponent);
  });

  // US 13.1 : seuls les biens achetés par l'utilisateur apparaissent, répartis selon leur avis.
  it('affiche les biens achetés : à évaluer d’un côté, avec leur avis publié de l’autre', async () => {
    await render();

    expect(text('.achat-card__title')).toEqual(['Maison à Seraing']);
    expect(text('.avis-publie__title')).toEqual(['Maison à Liège']);
    expect(text('.avis-publie__comment')).toEqual(['mesAvis.card.comment']);
    expect(element().querySelector('.avis-publie app-avis-stars')).not.toBeNull();
    expect(text('.stat-card__value')).toEqual(['2', '1', '1']);
  });

  it('montre un état vide quand l’utilisateur n’a rien acheté', async () => {
    api.achats = [];
    await render();

    expect(element().querySelector('app-empty-state')?.textContent).toContain('mesAvis.states.empty');
    expect(element().querySelector('.mes-avis__stats')).toBeNull();
  });

  it('affiche une erreur claire et recharge la liste avec « Réessayer »', async () => {
    api.loadError = new HttpErrorResponse({ status: 500 });
    await render();
    expect(element().querySelector('app-alert')?.textContent).toContain('mesAvis.states.loadError');

    api.loadError = null;
    element().querySelector<HTMLButtonElement>('app-alert button')!.click();
    fixture.detectChanges();

    expect(api.getMesAchats).toHaveBeenCalledTimes(2);
    expect(text('.achat-card__title')).toEqual(['Maison à Seraing']);
  });

  it('invite à se connecter quand la session est absente', async () => {
    api.loadError = new HttpErrorResponse({ status: 401 });
    await render();

    expect(element().querySelector('app-alert a[href="/login"]')).not.toBeNull();
  });

  // US 13.1 : après publication, la page est actualisée et la vignette affiche la note et le message.
  it('publie l’avis, recharge la liste et affiche la note et le message dans la vignette', async () => {
    await render();

    publish('  Très bon vendeur  ');

    expect(api.publier).toHaveBeenCalledWith(3, { rating: 4, comment: 'Très bon vendeur' });
    expect(api.getMesAchats).toHaveBeenCalledTimes(2);
    expect(all('.achat-card')).toHaveLength(0);
    expect(text('.avis-publie__title')).toEqual(['Maison à Seraing', 'Maison à Liège']);
    expect(element().querySelector('.avis-publie app-avis-stars [role="img"]')).not.toBeNull();
    expect(text('.mes-avis__sr-only')).toEqual(['mesAvis.announce.published']);
  });

  it('n’envoie qu’une requête lors d’un double clic sur « Publier »', async () => {
    api.pendingResponse = new Subject<AvisVente>();
    await render();

    publish('Très bon vendeur');
    element().querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    fixture.detectChanges();

    expect(api.publier).toHaveBeenCalledTimes(1);
    expect(text('button[type="submit"]')).toEqual(['send mesAvis.form.publishing']);
  });

  it('affiche dans la vignette l’erreur renvoyée par l’API', async () => {
    api.actionError = new HttpErrorResponse({ status: 409, error: { code: 'AVIS_ALREADY_EXISTS' } });
    await render();

    publish('Très bon vendeur');

    expect(text('.avis-vente-form__server-error')).toEqual(['mesAvis.errors.AVIS_ALREADY_EXISTS']);
  });

  // US 13.2 : une poubelle par avis publié, avec un nom accessible traduit.
  it('présente une poubelle pour chaque avis publié', async () => {
    api.achats = [buildAchat(4, { review: buildAvis() }), buildAchat(5, { review: buildAvis() })];
    await render();

    const buttons = all('.avis-publie__delete');
    expect(buttons).toHaveLength(2);
    expect(buttons.every((button) => button.getAttribute('aria-label') === 'mesAvis.card.deleteLabel')).toBe(true);
    expect(buttons.every((button) => button.querySelector('.material-symbols-outlined')?.textContent === 'delete')).toBe(true);
  });

  // US 13.2 : le clic supprime l'avis, qui disparaît après actualisation ; un nouvel avis peut être publié.
  it('supprime l’avis, ne l’affiche plus après rechargement et propose de nouveau le formulaire', async () => {
    await render();

    all('.avis-publie__delete')[0]!.click();
    fixture.detectChanges();

    expect(api.supprimer).toHaveBeenCalledWith(1);
    expect(api.getMesAchats).toHaveBeenCalledTimes(2);
    expect(all('.avis-publie')).toHaveLength(0);
    expect(text('.achat-card__title')).toEqual(['Maison à Seraing', 'Maison à Liège']);

    publish('Nouvel avis');
    expect(api.publier).toHaveBeenCalledWith(3, { rating: 4, comment: 'Nouvel avis' });
  });
});

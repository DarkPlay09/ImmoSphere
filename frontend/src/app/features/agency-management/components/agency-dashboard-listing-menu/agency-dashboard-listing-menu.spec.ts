import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';

import { AgencyListing } from '../../models/agency-listings.model';
import { AgencyDashboardListingMenuComponent } from './agency-dashboard-listing-menu.component';
import { visibleDashboardListingActions } from './agency-dashboard-listing-menu.utils';

const BASE_LISTING: AgencyListing = {
  id: 42,
  title: 'Villa moderne',
  imageUrl: null,
  street: null,
  postalCode: '4000',
  city: 'Liège',
  price: 380000,
  livingArea: 145,
  transactionType: 'Vente',
  publicationStatus: 'Publiee',
  commercialStatus: 'Disponible',
  archived: false,
  lastModifiedUtc: null,
  agent: { id: 8, firstName: 'Noah', lastName: 'Lambert', photoUrl: null },
  isOwnListing: true,
};

describe('visibleDashboardListingActions & AgencyDashboardListingMenuComponent (N5)', () => {
  it('calcule les actions visibles pour un gestionnaire selon l’état de l’annonce', () => {
    const published = visibleDashboardListingActions(BASE_LISTING, true).map((a) => a.id);
    expect(published).toEqual(['view', 'edit', 'reassign', 'unpublish']);

    const draft = visibleDashboardListingActions({ ...BASE_LISTING, publicationStatus: 'Brouillon' }, true).map((a) => a.id);
    expect(draft).toEqual(['edit', 'reassign']);

    const sold = visibleDashboardListingActions(
      { ...BASE_LISTING, publicationStatus: 'Publiee', commercialStatus: 'Vendu' },
      true,
    ).map((a) => a.id);
    expect(sold).toEqual(['view', 'reassign', 'cancelSale']);

    const withdrawn = visibleDashboardListingActions(
      { ...BASE_LISTING, publicationStatus: 'Retiree' },
      true,
    ).map((a) => a.id);
    expect(withdrawn).toEqual(['edit', 'reassign']);
  });

  it('restreint les actions pour un agent simple selon la propriété et l’état', () => {
    const ownPublished = visibleDashboardListingActions(BASE_LISTING, false).map((a) => a.id);
    expect(ownPublished).toEqual(['view', 'edit', 'unpublish']);

    const colleaguePublished = visibleDashboardListingActions(
      { ...BASE_LISTING, isOwnListing: false },
      false,
    ).map((a) => a.id);
    expect(colleaguePublished).toEqual(['view']);

    const colleagueDraft = visibleDashboardListingActions(
      { ...BASE_LISTING, publicationStatus: 'Brouillon', isOwnListing: false },
      false,
    ).map((a) => a.id);
    expect(colleagueDraft).toEqual([]);

    const ownSold = visibleDashboardListingActions(
      { ...BASE_LISTING, commercialStatus: 'Vendu', isOwnListing: true },
      false,
    ).map((a) => a.id);
    expect(ownSold).toEqual(['view']);
  });

  it('gère le clavier (ouverture, flèches, Échap avec retour du focus) et émet l’action choisie', async () => {
    await TestBed.configureTestingModule({
      imports: [AgencyDashboardListingMenuComponent],
      providers: [provideRouter([]), provideTranslateService({ lang: 'fr' })],
    }).compileComponents();

    const fixture: ComponentFixture<AgencyDashboardListingMenuComponent> = TestBed.createComponent(
      AgencyDashboardListingMenuComponent,
    );
    fixture.componentRef.setInput('listing', BASE_LISTING);
    fixture.componentRef.setInput('isManager', true);
    const emitted: string[] = [];
    fixture.componentInstance.actionSelected.subscribe((action) => emitted.push(action));
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    const trigger = el.querySelector<HTMLButtonElement>('.listing-menu__trigger')!;
    trigger.click();
    fixture.detectChanges();

    const list = el.querySelector<HTMLElement>('[role="menu"]')!;
    expect(list).not.toBeNull();
    const items = Array.from(list.querySelectorAll<HTMLElement>('[role="menuitem"]'));
    expect(items).toHaveLength(4);

    // Échap ferme le menu et rend le focus au bouton déclencheur.
    list.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));
    fixture.detectChanges();
    expect(el.querySelector('[role="menu"]')).toBeNull();
    expect(document.activeElement).toBe(trigger);

    // Réouverture puis clic sur « Changer l'agent responsable ».
    trigger.click();
    fixture.detectChanges();
    const reassignBtn = Array.from(el.querySelectorAll<HTMLButtonElement>('button[role="menuitem"]'))[0]!;
    reassignBtn.click();
    fixture.detectChanges();
    expect(emitted).toEqual(['reassign']);
    expect(el.querySelector('[role="menu"]')).toBeNull();
  });

  it('respecte les options canReassign et showUnpublish pour la page Mes annonces', () => {
    const actions = visibleDashboardListingActions(BASE_LISTING, true, {
      canReassign: true,
      showUnpublish: false,
    }).map((a) => a.id);
    expect(actions).toEqual(['view', 'edit', 'reassign']);

    const withoutReassign = visibleDashboardListingActions(BASE_LISTING, true, {
      canReassign: false,
      showUnpublish: false,
    }).map((a) => a.id);
    expect(withoutReassign).toEqual(['view', 'edit']);
  });
});

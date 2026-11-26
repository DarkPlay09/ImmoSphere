import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';

import { MOCK_AGENCE_ID_ONE_REVIEW, MOCK_AGENCE_ID_WITH_REVIEWS } from '../data/avis.mock';
import { AVIS_PAGE_SIZE, AvisService } from './avis.service';

describe('AvisService (données factices)', () => {
  let service: AvisService;

  beforeEach(() => {
    service = TestBed.inject(AvisService);
  });

  it('renvoie la première page de 10 avis par défaut, avec les agrégats de tous les avis', async () => {
    const page = await firstValueFrom(service.getByAgence(MOCK_AGENCE_ID_WITH_REVIEWS));

    expect(AVIS_PAGE_SIZE).toBe(10);
    expect(page.page).toBe(1);
    expect(page.pageSize).toBe(AVIS_PAGE_SIZE);
    expect(page.reviews).toHaveLength(10);
    expect(page.reviewCount).toBe(12);
    expect(page.averageRating).toBe(4.3);
  });

  it('renvoie la page demandée (dernière page incomplète)', async () => {
    const page = await firstValueFrom(service.getByAgence(MOCK_AGENCE_ID_WITH_REVIEWS, 2));

    expect(page.page).toBe(2);
    expect(page.reviews).toHaveLength(2);
  });

  it('respecte la taille de page demandée', async () => {
    const page = await firstValueFrom(service.getByAgence(MOCK_AGENCE_ID_WITH_REVIEWS, 1, 5));

    expect(page.pageSize).toBe(5);
    expect(page.reviews).toHaveLength(5);
  });

  it('ne renvoie que les avis de l’agence demandée', async () => {
    const page = await firstValueFrom(service.getByAgence(MOCK_AGENCE_ID_ONE_REVIEW));

    expect(page.reviewCount).toBe(1);
    expect(page.reviews).toHaveLength(1);
    expect(page.averageRating).toBe(page.reviews[0]!.rating);
  });

  it('renvoie une page vide et une note `null` pour une agence sans avis', async () => {
    const page = await firstValueFrom(service.getByAgence(999));

    expect(page.reviewCount).toBe(0);
    expect(page.averageRating).toBeNull();
    expect(page.reviews).toEqual([]);
  });
});

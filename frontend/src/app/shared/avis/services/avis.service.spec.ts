import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';

import {
  MOCK_AGENCE_ID_CAPITAL_HABITAT,
  MOCK_AGENCE_ID_HORIZON_IMMO_LIEGE,
  MOCK_AGENCE_ID_UCCLE_PATRIMOINE,
} from '../data/avis.mock';
import { AVIS_PAGE_SIZE, AvisService } from './avis.service';

describe('AvisService (données factices)', () => {
  let service: AvisService;

  beforeEach(() => {
    service = TestBed.inject(AvisService);
  });

  // Mêmes chiffres que la liste des agences (`GET /api/agences`, calculés en base locale).
  it.each([
    [MOCK_AGENCE_ID_UCCLE_PATRIMOINE, 3, 4.7],
    [MOCK_AGENCE_ID_HORIZON_IMMO_LIEGE, 5, 4.6],
    [MOCK_AGENCE_ID_CAPITAL_HABITAT, 4, 4],
  ])('donne pour l’agence %s le même nombre d’avis (%s) et la même moyenne (%s) que la liste', async (id, count, average) => {
    const page = await firstValueFrom(service.getByAgence(id));

    expect(page.reviewCount).toBe(count);
    expect(page.averageRating).toBe(average);
    expect(page.reviews).toHaveLength(count);
  });

  it('renvoie la première page de 10 avis par défaut', async () => {
    const page = await firstValueFrom(service.getByAgence(MOCK_AGENCE_ID_HORIZON_IMMO_LIEGE));

    expect(AVIS_PAGE_SIZE).toBe(10);
    expect(page.page).toBe(1);
    expect(page.pageSize).toBe(AVIS_PAGE_SIZE);
  });

  it('renvoie la page et la taille demandées (dernière page incomplète)', async () => {
    const page = await firstValueFrom(service.getByAgence(MOCK_AGENCE_ID_HORIZON_IMMO_LIEGE, 3, 2));

    expect(page.page).toBe(3);
    expect(page.pageSize).toBe(2);
    expect(page.reviews).toHaveLength(1);
    expect(page.reviewCount).toBe(5);
  });

  it.each([1, 2, 999])('renvoie une page vide et une note `null` pour l’agence %s, sans avis', async (id) => {
    const page = await firstValueFrom(service.getByAgence(id));

    expect(page.reviewCount).toBe(0);
    expect(page.averageRating).toBeNull();
    expect(page.reviews).toEqual([]);
  });
});

import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { provideTranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';

import { NotariesApiService } from '../../data-access/notaries-api.service';
import { NotariesListComponent } from './notaries-list.component';

const PROVINCES = [
  { id: 1, libelle: 'Liège' },
  { id: 2, libelle: 'Anvers' },
  { id: 3, libelle: 'Bruxelles-Capitale' },
];

describe('NotariesListComponent', () => {
  const search = vi.fn(() => of([]));
  let harness: RouterTestingHarness;

  beforeEach(async () => {
    search.mockReset();
    search.mockReturnValue(of([]));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'notaires', component: NotariesListComponent }]),
        provideTranslateService(),
        { provide: NotariesApiService, useValue: { search, getProvinces: () => of(PROVINCES) } },
      ],
    });
    harness = await RouterTestingHarness.create();
  });

  async function open(url: string): Promise<NotariesListComponent> {
    const component = await harness.navigateByUrl(url, NotariesListComponent);
    harness.detectChanges();
    await harness.fixture.whenStable();
    harness.detectChanges();
    return component;
  }

  it('charge la liste et toutes les provinces dès l’arrivée sur la page', async () => {
    const component = await open('/notaires');
    expect(search).toHaveBeenCalledWith({ name: null, city: null, province: null });
    expect(component.loaded()).toBe(true);
    const options = harness.routeNativeElement!.querySelectorAll<HTMLOptionElement>('#notaries-search-province option');
    expect(Array.from(options, (option) => option.value)).toEqual([
      '', 'Liège', 'Anvers', 'Bruxelles-Capitale',
    ]);
  });

  it('relance la recherche après une modification des critères de l’URL', async () => {
    await open('/notaires');
    await open('/notaires?name=Dubois&city=Liège&province=Anvers');
    expect(search).toHaveBeenLastCalledWith({ name: 'Dubois', city: 'Liège', province: 'Anvers' });
    await open('/notaires');
    expect(search).toHaveBeenLastCalledWith({ name: null, city: null, province: null });
  });

  it('ne transmet pas un code postal comme localité et ne relance pas le tri', async () => {
    await open('/notaires?city=4000&province=Liège');
    expect(search).toHaveBeenLastCalledWith({ name: null, city: null, province: 'Liège' });
    const calls = search.mock.calls.length;
    await open('/notaires?city=4000&province=Liège&sort=rating&page=2');
    expect(search).toHaveBeenCalledTimes(calls);
  });

  it('affiche une erreur puis accepte une nouvelle recherche', async () => {
    search.mockReturnValueOnce(throwError(() => new Error('Réseau')));
    const component = await open('/notaires');
    expect(component.hasError()).toBe(true);
    await open('/notaires?name=Dubois');
    expect(component.loaded()).toBe(true);
  });
});

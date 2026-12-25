import { Location } from '@angular/common';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, RouterOutlet } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { provideTranslateService } from '@ngx-translate/core';

import { routes } from '../../../app.routes';
import { MainLayoutComponent } from '../../../layout/main-layout/main-layout.component';

@Component({ template: '<h1>Page de départ</h1>' })
class TestStartPage {}

describe('Page introuvable', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'depart-test', component: TestStartPage }, ...routes]),
        provideTranslateService(),
      ],
    }).overrideComponent(MainLayoutComponent, {
      set: { imports: [RouterOutlet], template: '<router-outlet />' },
    });
  });

  it('affiche la 404 en accès direct, y compris sous une section existante', async () => {
    const harness = await RouterTestingHarness.create('/account/page-inconnue');
    const page = harness.routeNativeElement!;

    expect(page.querySelector('h1')?.textContent?.trim()).toBe('notFound.title');
    expect(Array.from(page.querySelectorAll('a'), (link) => link.getAttribute('href'))).toEqual(['/', '/properties']);
    expect(page.querySelector('button')).toBeNull();
  });

  it('propose le retour après une navigation depuis le site', async () => {
    const harness = await RouterTestingHarness.create('/depart-test');
    expect(harness.routeNativeElement?.querySelector('h1')?.textContent).toBe('Page de départ');
    await harness.navigateByUrl('/adresse-inconnue');
    const back = vi.spyOn(TestBed.inject(Location), 'back');

    harness.routeNativeElement!.querySelector('button')!.click();

    expect(back).toHaveBeenCalledOnce();
  });
});

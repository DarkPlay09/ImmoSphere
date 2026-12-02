import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';

import { environment } from '../../../../../../environments/environments';
import { buildAchat } from '../../data/achat-avis.mock';
import { AchatAEvaluerCardComponent } from './achat-a-evaluer-card.component';

describe('AchatAEvaluerCardComponent', () => {
  let fixture: ComponentFixture<AchatAEvaluerCardComponent>;

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const placeholder = (): HTMLElement | null => element().querySelector('.achat-card__placeholder');

  const render = (imageUrl: string | null): void => {
    TestBed.configureTestingModule({
      imports: [AchatAEvaluerCardComponent],
      providers: [provideTranslateService()],
    });
    fixture = TestBed.createComponent(AchatAEvaluerCardComponent);
    fixture.componentRef.setInput('achat', buildAchat(1, { bien: { id: 1, title: 'Maison', city: 'Spa', imageUrl } }));
    fixture.detectChanges();
  };

  it('charge la photo depuis l’API, comme la liste des biens', () => {
    render('/images/properties/demo/villa.png');

    expect(element().querySelector('img')?.getAttribute('src')).toBe(
      `${environment.apiUrl}/images/properties/demo/villa.png`,
    );
    expect(placeholder()).toBeNull();
  });

  it('affiche un visuel de remplacement quand le bien n’a pas de photo', () => {
    render(null);

    expect(element().querySelector('img')).toBeNull();
    expect(placeholder()?.getAttribute('role')).toBe('img');
    expect(placeholder()?.getAttribute('aria-label')).toBe('mesAvis.card.noPhoto');
  });

  it('remplace la photo qui échoue au chargement par le visuel de remplacement', () => {
    render('/images/introuvable.png');

    element().querySelector('img')!.dispatchEvent(new Event('error'));
    fixture.detectChanges();

    expect(element().querySelector('img')).toBeNull();
    expect(placeholder()).not.toBeNull();
  });
});

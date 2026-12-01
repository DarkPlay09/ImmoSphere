import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';

import { PublierAvisRequest } from '../../models/achat-avis.model';
import { COMMENT_MAX_LENGTH } from '../../utils/mes-avis.utils';
import { AvisVenteFormComponent } from './avis-vente-form.component';

describe('AvisVenteFormComponent', () => {
  let fixture: ComponentFixture<AvisVenteFormComponent>;
  let emitted: PublierAvisRequest[];

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const textarea = (): HTMLTextAreaElement => element().querySelector('textarea')!;
  const select = (): HTMLSelectElement => element().querySelector('select')!;
  const submitButton = (): HTMLButtonElement => element().querySelector('button[type="submit"]')!;

  const fill = (comment: string, ratingIndex: number | null): void => {
    textarea().value = comment;
    textarea().dispatchEvent(new Event('input'));
    if (ratingIndex !== null) {
      select().selectedIndex = ratingIndex;
      select().dispatchEvent(new Event('change'));
    }
    fixture.detectChanges();
  };

  const submit = (): void => {
    submitButton().click();
    fixture.detectChanges();
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AvisVenteFormComponent],
      providers: [provideTranslateService()],
    }).compileComponents();

    fixture = TestBed.createComponent(AvisVenteFormComponent);
    fixture.componentRef.setInput('venteId', 7);
    emitted = [];
    fixture.componentInstance.submitted.subscribe((request) => emitted.push(request));
    fixture.detectChanges();
  });

  it('propose un champ message et une liste déroulante de notes de 1 à 5 avec leurs libellés', () => {
    expect(element().querySelector('label[for="avis-vente-7-comment"]')).not.toBeNull();
    expect(element().querySelector('label[for="avis-vente-7-rating"]')).not.toBeNull();
    const options = Array.from(select().options).slice(1);
    expect(options.map((option) => option.textContent?.trim())).toEqual(Array(5).fill('mesAvis.form.ratingOption'));
  });

  // US 13.1 : la publication est refusée si le message est vide ; la note est aussi obligatoire.
  it.each([
    ['sans message', '', 4],
    ['avec un message fait d’espaces', '    ', 4],
    ['sans note', 'Très bon vendeur', null],
  ])('garde « Publier » inactif et n’émet rien %s', (_cas, comment, ratingIndex) => {
    fill(comment, ratingIndex);

    expect(submitButton().getAttribute('aria-disabled')).toBe('true');
    submit();

    expect(emitted).toEqual([]);
    expect(element().querySelector('[role="alert"]')).not.toBeNull();
  });

  it('affiche l’erreur du message à côté du champ et la relie au champ', () => {
    fill('', 4);
    submit();

    const error = element().querySelector('#avis-vente-7-comment-error');
    expect(error?.textContent?.trim()).toBe('mesAvis.form.errors.commentRequired');
    expect(textarea().getAttribute('aria-describedby')).toBe('avis-vente-7-comment-error');
    expect(textarea().getAttribute('aria-invalid')).toBe('true');
  });

  it('signale un message trop long', () => {
    fill('a'.repeat(COMMENT_MAX_LENGTH + 1), 4);
    submit();

    expect(element().querySelector('#avis-vente-7-comment-error')?.textContent?.trim()).toBe(
      'mesAvis.form.errors.commentTooLong',
    );
    expect(emitted).toEqual([]);
  });

  it('émet la note et le message nettoyé quand le formulaire est complet', () => {
    fill('  Très bon vendeur  ', 4);

    expect(submitButton().getAttribute('aria-disabled')).toBe('false');
    submit();

    expect(emitted).toEqual([{ rating: 4, comment: 'Très bon vendeur' }]);
  });

  it('n’émet rien pendant l’envoi et affiche l’erreur de l’API', () => {
    fixture.componentRef.setInput('pending', true);
    fixture.componentRef.setInput('errorKey', 'mesAvis.errors.AVIS_ALREADY_EXISTS');
    fill('Très bon vendeur', 4);

    submit();

    expect(emitted).toEqual([]);
    expect(submitButton().getAttribute('aria-busy')).toBe('true');
    expect(element().querySelector('.avis-vente-form__server-error')?.textContent?.trim()).toBe(
      'mesAvis.errors.AVIS_ALREADY_EXISTS',
    );
  });
});

import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import {
  catchError,
  finalize,
  forkJoin,
  map,
  merge,
  Observable,
  of,
  startWith,
  Subject,
  switchMap,
  takeUntil,
  timer,
} from 'rxjs';

import {
  AdresseApiService,
  AdresseBest,
  LangueAdresse,
  ResultatConfirmationAdresse,
  SuggestionRue,
} from '../../../../shared/adresses/data-access/adresse-api.service';
import { PropertySearchOptionsService } from '../../../../shared/properties/data-access/property-search-options.service';
import { PropertySearchOption } from '../../../../shared/properties/models/property-search-options.model';
import {
  PropertyDraftDetail,
  PublishPropertyApiService,
  UpdatePropertyDraftRequest,
} from '../../data-access/publish-property-api.service';

type EtatSuggestionsRues =
  | { statut: 'repos' | 'chargement' | 'indisponible' }
  | { statut: 'resultats'; rues: SuggestionRue[] };

type EtatConfirmationAdresse =
  | { statut: 'repos' | 'saisieIncomplete' | 'verification' }
  | ResultatConfirmationAdresse;

function normaliserBoite(boite: string | null): string | null {
  const saisie = boite?.trim() ?? '';
  const prefixeBoite =
    /^(?:bo[iî]te|bte|b|bus|aanvulling|box|unit|apt|apartment|zusatz|briefkasten|wohnung)\s*[.:]?\s*(\d+)$/i;
  return saisie.replace(prefixeBoite, '$1') || null;
}

@Component({
  selector: 'app-publish-property-location',
  standalone: true,
  imports: [ReactiveFormsModule, TranslatePipe],
  templateUrl: './location.component.html',
  styleUrl: './location.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LocationComponent implements OnInit {
  private readonly formBuilder = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly publishApi = inject(PublishPropertyApiService);
  private readonly adresseApi = inject(AdresseApiService);
  private readonly translate = inject(TranslateService);
  private readonly optionsService = inject(PropertySearchOptionsService);
  private readonly destroyRef = inject(DestroyRef);

  readonly steps = ['property', 'location', 'features', 'presentation', 'price'] as const;
  readonly provinces = signal<PropertySearchOption[]>([]);
  readonly loading = signal(true);
  readonly loadError = signal(false);
  readonly saving = signal(false);
  readonly saveSucceeded = signal(false);
  readonly submitError = signal(false);
  readonly continuing = signal(false);
  readonly suggestionsRues = signal<EtatSuggestionsRues>({ statut: 'repos' });
  readonly identifiantRueBest = signal<string | null>(null);
  readonly confirmationAdresse = signal<EtatConfirmationAdresse>({ statut: 'repos' });

  private readonly annulationConfirmation = new Subject<void>();
  private readonly draft = signal<PropertyDraftDetail | null>(null);
  private draftId: number | null = null;

  readonly form = this.formBuilder.group({
    rue: ['', [Validators.required, Validators.maxLength(150)]],
    numero: ['', [Validators.required, Validators.maxLength(20)]],
    boite: ['', Validators.maxLength(20)],
    codePostal: ['', [Validators.required, Validators.pattern(/^\d{4}$/)]],
    localite: ['', [Validators.required, Validators.maxLength(100)]],
    provinceId: this.formBuilder.control<number | null>(null, Validators.required),
    adresseConfidentielle: this.formBuilder.nonNullable.control(true),
  });

  ngOnInit(): void {
    this.observerSaisieAdresse();
    const { rue, codePostal, numero, boite } = this.form.controls;
    merge(rue.valueChanges, codePostal.valueChanges, numero.valueChanges, boite.valueChanges)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.reinitialiserConfirmation());
    this.loadDraft();
  }

  private observerSaisieAdresse(): void {
    const { codePostal, rue } = this.form.controls;

    merge(codePostal.valueChanges, rue.valueChanges)
      .pipe(
        switchMap((): Observable<EtatSuggestionsRues> => {
          this.identifiantRueBest.set(null);
          const code = codePostal.value?.trim() ?? '';
          const saisie = rue.value?.trim() ?? '';
          if (!/^\d{4}$/.test(code) || saisie.length < 2) {
            return of({ statut: 'repos' });
          }

          return timer(300).pipe(
            switchMap(() => this.adresseApi.suggererRues(code, saisie, this.langueAdresse())),
            map((rues): EtatSuggestionsRues => ({ statut: 'resultats', rues })),
            catchError(() => of<EtatSuggestionsRues>({ statut: 'indisponible' })),
            startWith<EtatSuggestionsRues>({ statut: 'chargement' }),
          );
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((etat) => this.suggestionsRues.set(etat));
  }

  selectionnerRue(suggestion: SuggestionRue): void {
    this.reinitialiserConfirmation();
    const rue = this.form.controls.rue;
    rue.setValue(suggestion.rue, { emitEvent: false });
    rue.markAsDirty();
    this.identifiantRueBest.set(suggestion.identifiantRueBest);
    this.suggestionsRues.set({ statut: 'repos' });
  }

  verifierAdresse(): void {
    const { rue, codePostal, numero, boite } = this.form.controls;
    const nomRue = rue.value?.trim() ?? '';
    const numeroSaisi = numero.value?.trim() ?? '';
    const code = codePostal.value?.trim() ?? '';
    if (!nomRue || !numeroSaisi || !code || [rue, codePostal, numero, boite].some((champ) => champ.invalid)) {
      rue.markAsTouched();
      codePostal.markAsTouched();
      numero.markAsTouched();
      boite.markAsTouched();
      this.confirmationAdresse.set({ statut: 'saisieIncomplete' });
      return;
    }

    const identifiantRueBest = this.identifiantRueBest();
    this.lancerConfirmation(
      this.adresseApi.confirmerAdresse({
        rue: identifiantRueBest ? null : nomRue,
        identifiantRueBest,
        codePostal: code,
        numero: numeroSaisi,
        boite: normaliserBoite(boite.value),
        langue: this.langueAdresse(),
      }),
    );
  }

  choisirAdresse(adresse: AdresseBest): void {
    this.lancerConfirmation(
      this.adresseApi.confirmerParIdentifiant(adresse.identifiantBest, this.langueAdresse()),
    );
  }

  private lancerConfirmation(resultat: Observable<ResultatConfirmationAdresse>): void {
    this.reinitialiserConfirmation();
    this.confirmationAdresse.set({ statut: 'verification' });
    resultat
      .pipe(takeUntil(this.annulationConfirmation), takeUntilDestroyed(this.destroyRef))
      .subscribe((confirmation) => {
        if (confirmation.statut === 'confirmee') {
          this.form.controls.localite.setValue(confirmation.adresse.localite);
          this.form.controls.localite.markAsDirty();
        }
        this.confirmationAdresse.set(confirmation);
      });
  }

  private reinitialiserConfirmation(): void {
    this.annulationConfirmation.next();
    this.confirmationAdresse.set({ statut: 'repos' });
  }

  private langueAdresse(): LangueAdresse {
    const langue = this.translate.currentLang();
    return langue === 'nl' || langue === 'de' ? langue : 'fr';
  }

  loadDraft(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));
    if (!Number.isInteger(id) || id <= 0) {
      this.loading.set(false);
      this.loadError.set(true);
      return;
    }

    this.draftId = id;
    this.loading.set(true);
    this.loadError.set(false);

    forkJoin({
      draft: this.publishApi.getDraft(id),
      options: this.optionsService.getOptions(),
    })
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.loading.set(false)),
      )
      .subscribe({
        next: ({ draft, options }) => {
          this.draft.set(draft);
          this.provinces.set(options.provinces);
          this.form.patchValue(
            {
              rue: draft.rue ?? '',
              numero: draft.numero ?? '',
              boite: draft.boite ?? '',
              codePostal: draft.codePostal ?? '',
              localite: draft.localite ?? '',
              provinceId: draft.provinceId ?? null,
              adresseConfidentielle: draft.adresseConfidentielle ?? true,
            },
            { emitEvent: false },
          );
        },
        error: () => this.loadError.set(true),
      });
  }

  hasError(controlName: keyof typeof this.form.controls, error: string): boolean {
    const control = this.form.controls[controlName];
    return control.touched && control.hasError(error);
  }

  cancel(): void {
    void this.router.navigate(['/']);
  }

  backToPropertyType(): void {
    if (this.draftId !== null) {
      void this.router.navigate(['/publier-un-bien'], {
        queryParams: { draftId: this.draftId },
      });
    }
  }

  saveDraft(continueAfterSave = false): void {
    const draft = this.draft();
    const id = this.draftId;

    this.form.markAllAsTouched();
    if (draft === null || id === null || this.form.invalid || this.saving()) {
      return;
    }

    this.saving.set(true);
    this.continuing.set(continueAfterSave);
    this.saveSucceeded.set(false);
    this.submitError.set(false);

    this.publishApi
      .updateDraft(id, this.toUpdateRequest(draft))
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => {
          this.saving.set(false);
          this.continuing.set(false);
        }),
      )
      .subscribe({
        next: () => {
          this.draft.set({ ...draft, ...this.toUpdateRequest(draft) });
          this.saveSucceeded.set(true);
          if (continueAfterSave) {
            void this.router.navigate(['/publier-un-bien', id, 'caracteristiques']);
          }
        },
        error: () => this.submitError.set(true),
      });
  }

  private toUpdateRequest(draft: PropertyDraftDetail): UpdatePropertyDraftRequest {
    const values = this.form.getRawValue();
    const {
      id: _id,
      statutPublication: _statutPublication,
      cheminPeb: _cheminPeb,
      ...persistedValues
    } = draft;

    return {
      ...persistedValues,
      rue: (values.rue ?? '').trim(),
      numero: (values.numero ?? '').trim(),
      boite: normaliserBoite(values.boite),
      codePostal: (values.codePostal ?? '').trim(),
      localite: (values.localite ?? '').trim(),
      provinceId: values.provinceId,
      adresseConfidentielle: values.adresseConfidentielle,
    };
  }
}

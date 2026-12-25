import { LOCAL_DRAFT_ID, PublicationWorkspaceApi } from '../../data-access/publication-workspace.api';
import { PublicationSaveValidationComponent } from '../../components/publication-save-validation.component';
import { PublicationReadinessError } from '../../utils/publication-readiness';
import { returnAfterDraftSave } from '../../utils/return-after-draft-save';
import {
  navigateToPublicationStep,
  PUBLICATION_STEPS,
  PublicationStep,
} from '../../utils/publication-steps';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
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
  EMPTY,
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
  DemandeConfirmationAdresse,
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

type AdresseEnregistree = Pick<AdresseBest, 'identifiantBest' | 'rue' | 'numero' | 'boite' | 'codePostal' | 'localite'>;

type EtatConfirmationAdresse =
  | { statut: 'repos' | 'saisieIncomplete' | 'verification' }
  | { statut: 'enregistree'; adresse: AdresseEnregistree }
  | ResultatConfirmationAdresse;

function normaliserBoite(boite: string | null): string | null {
  const saisie = boite?.trim() ?? '';
  const prefixeBoite =
    /^(?:bo[iî]te|bte|b|bus|aanvulling|box|unit|apt|apartment|zusatz|briefkasten|wohnung)\s*[.:]?\s*(\d+)$/i;
  return saisie.replace(prefixeBoite, '$1') || null;
}

function normaliserLibelle(libelle: string): string {
  return libelle
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .replace(/[^a-z0-9]/gi, '')
    .toLowerCase();
}

@Component({
  selector: 'app-publish-property-location',
  standalone: true,
  imports: [ReactiveFormsModule, TranslatePipe, PublicationSaveValidationComponent],
  templateUrl: './location.component.html',
  styleUrl: './location.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LocationComponent implements OnInit {
  private readonly formBuilder = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly publishApi = inject(PublishPropertyApiService);
  private readonly workspace =
    this.publishApi instanceof PublicationWorkspaceApi ? this.publishApi : null;
  private readonly adresseApi = inject(AdresseApiService);
  private readonly translate = inject(TranslateService);
  private readonly optionsService = inject(PropertySearchOptionsService);
  private readonly destroyRef = inject(DestroyRef);

  readonly steps = PUBLICATION_STEPS;

  goToStep(step: PublicationStep): void {
    if (this.draftId !== null) navigateToPublicationStep(this.router, this.draftId, step);
  }
  readonly provinces = signal<PropertySearchOption[]>([]);
  readonly loading = signal(true);
  readonly loadError = signal(false);
  readonly saving = signal(false);
  readonly saveSucceeded = signal(false);
  readonly submitError = signal<'brouillon' | 'adresse' | null>(null);
  readonly continuing = signal(false);
  readonly suggestionsRues = signal<EtatSuggestionsRues>({ statut: 'repos' });
  readonly identifiantRueBest = signal<string | null>(null);
  readonly confirmationAdresse = signal<EtatConfirmationAdresse>({ statut: 'repos' });
  readonly suggestionsAdresseVisibles = signal(false);

  private readonly annulationConfirmation = new Subject<void>();
  private readonly demandeVerificationAutomatique = new Subject<void>();
  private readonly draft = signal<PropertyDraftDetail | null>(null);
  protected readonly isEditingExisting = computed(() => {
    const draft = this.draft();
    return draft !== null && (draft.statutPublication !== 'Brouillon' || draft.estProprietaire === false);
  });
  protected readonly saveLabelKey = computed(() => this.draft()?.statutPublication === 'Publiee'
    ? 'publishProperty.actions.savePublished'
    : 'publishProperty.actions.save');
  private draftId: number | null = null;

  readonly form = this.formBuilder.group({
    rue: ['', Validators.maxLength(150)],
    numero: ['', Validators.maxLength(20)],
    boite: ['', Validators.maxLength(20)],
    codePostal: ['', Validators.pattern(/^\d{4}$/)],
    localite: ['', Validators.maxLength(100)],
    provinceId: this.formBuilder.control<number | null>(null),
    adresseConfidentielle: this.formBuilder.nonNullable.control(true),
  });

  ngOnInit(): void {
    window.scrollTo({
      top: 0,
      left: 0,
      behavior: 'instant',
    });
    this.form.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
      if (this.workspace && this.form.dirty && this.draftId !== null) {
        this.stageLocalAddress();
      }
    });
    this.observerSaisieAdresse();
    this.demandeVerificationAutomatique
      .pipe(
        switchMap(() => timer(500)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(() => {
        if (this.saving() || this.saveSucceeded() || this.confirmationAdresse().statut !== 'repos')
          return;

        const demande = this.lireDemandeConfirmation();
        if (demande) this.lancerConfirmation(this.adresseApi.confirmerAdresse(demande));
      });

    const { rue, codePostal, numero, boite, localite } = this.form.controls;
    merge(
      rue.valueChanges,
      codePostal.valueChanges,
      numero.valueChanges,
      boite.valueChanges,
      localite.valueChanges,
    )
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.saveSucceeded.set(false);
        if (this.draftId !== null) this.workspace?.clearAddress(this.draftId);
        this.reinitialiserConfirmation();
        this.demandeVerificationAutomatique.next();
      });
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
    if (this.draftId !== null) this.workspace?.clearAddress(this.draftId);
    this.reinitialiserConfirmation();
    this.form.patchValue(
      {
        rue: suggestion.rue,
        codePostal: suggestion.codePostal,
        localite: suggestion.commune ?? '',
        provinceId: this.trouverProvinceId(suggestion.province),
      },
      { emitEvent: false },
    );
    this.form.controls.rue.markAsDirty();
    this.form.controls.codePostal.markAsDirty();
    this.form.controls.localite.markAsDirty();
    this.form.controls.provinceId.markAsDirty();
    this.identifiantRueBest.set(suggestion.identifiantRueBest);
    this.suggestionsRues.set({ statut: 'repos' });
    this.stageLocalAddress();
    this.demandeVerificationAutomatique.next();
  }

  private stageLocalAddress(): void {
    if (!this.workspace || this.draftId === null) return;
    const values = this.form.getRawValue();
    this.workspace.stageFields(this.draftId, {
      ...values,
      rue: values.rue?.trim(),
      numero: values.numero?.trim(),
      boite: normaliserBoite(values.boite),
      codePostal: values.codePostal?.trim(),
      localite: values.localite?.trim(),
    });
  }

  private lireDemandeConfirmation(): DemandeConfirmationAdresse | null {
    const { rue, codePostal, numero, boite } = this.form.controls;
    const nomRue = rue.value?.trim() ?? '';
    const numeroSaisi = numero.value?.trim() ?? '';
    const code = codePostal.value?.trim() ?? '';
    if (
      !nomRue ||
      !numeroSaisi ||
      !code ||
      [rue, codePostal, numero, boite].some((champ) => champ.invalid)
    ) {
      return null;
    }

    const identifiantRueBest = this.identifiantRueBest();
    return {
      rue: identifiantRueBest ? null : nomRue,
      identifiantRueBest,
      codePostal: code,
      numero: numeroSaisi,
      boite: normaliserBoite(boite.value),
      langue: this.langueAdresse(),
    };
  }

  verifierAdresse(apresConfirmation?: (confirmation: ResultatConfirmationAdresse) => void): void {
    const demande = this.lireDemandeConfirmation();
    if (!demande) {
      const { rue, codePostal, numero, boite } = this.form.controls;
      rue.markAsTouched();
      codePostal.markAsTouched();
      numero.markAsTouched();
      boite.markAsTouched();
      this.confirmationAdresse.set({ statut: 'saisieIncomplete' });
      return;
    }

    this.lancerConfirmation(this.adresseApi.confirmerAdresse(demande), apresConfirmation);
  }

  choisirAdresse(adresse: AdresseBest): void {
    this.lancerConfirmation(
      this.adresseApi.confirmerParIdentifiant(adresse.identifiantBest, this.langueAdresse()),
    );
  }

  private lancerConfirmation(
    resultat: Observable<ResultatConfirmationAdresse>,
    apresConfirmation?: (confirmation: ResultatConfirmationAdresse) => void,
  ): void {
    this.reinitialiserConfirmation();
    this.confirmationAdresse.set({ statut: 'verification' });
    resultat
      .pipe(takeUntil(this.annulationConfirmation), takeUntilDestroyed(this.destroyRef))
      .subscribe((confirmation) => {
        if (confirmation.statut === 'confirmee') {
          this.appliquerAdresseConfirmee(confirmation.adresse);
          if (this.workspace && this.draftId !== null) {
            this.workspace.rememberAddress(this.draftId, confirmation.adresse);
            if (this.form.dirty) {
              this.stageLocalAddress();
              this.workspace
                .enregistrerAdresse(
                  this.draftId,
                  confirmation.adresse.identifiantBest,
                  this.langueAdresse(),
                )
                .subscribe();
            }
          }
        }
        this.confirmationAdresse.set(confirmation);
        apresConfirmation?.(confirmation);
      });
  }

  private reinitialiserConfirmation(): void {
    this.annulationConfirmation.next();
    this.confirmationAdresse.set({ statut: 'repos' });
    this.suggestionsAdresseVisibles.set(false);
  }

  private langueAdresse(): LangueAdresse {
    const langue = this.translate.currentLang();
    return langue === 'nl' || langue === 'de' ? langue : 'fr';
  }

  loadDraft(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));
    if (!Number.isInteger(id) || (id <= 0 && !(this.workspace && id === LOCAL_DRAFT_ID))) {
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
          this.reinitialiserConfirmation();
          const adresseLocale = this.workspace?.stagedAddress(id);
          if (adresseLocale) {
            this.workspace?.rememberAddress(id, adresseLocale);
            this.confirmationAdresse.set({ statut: 'confirmee', adresse: adresseLocale });
          } else if (draft.identifiantAdresseBest) {
            this.confirmationAdresse.set({
              statut: 'enregistree',
              adresse: {
                identifiantBest: draft.identifiantAdresseBest,
                rue: draft.rue ?? '',
                numero: draft.numero ?? '',
                boite: draft.boite ?? null,
                codePostal: draft.codePostal ?? '',
                localite: draft.localite ?? '',
              },
            });
          } else {
            this.demandeVerificationAutomatique.next();
          }
        },
        error: () => this.loadError.set(true),
      });
  }

  hasError(controlName: keyof typeof this.form.controls, error: string): boolean {
    const control = this.form.controls[controlName];
    return control.touched && control.hasError(error);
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
    const confirmation = this.confirmationAdresse();

    this.form.markAllAsTouched();
    if (draft === null || id === null || this.saving() || confirmation.statut === 'verification') {
      return;
    }

    if (continueAfterSave && confirmation.statut === 'repos' && this.lireDemandeConfirmation()) {
      this.verifierAdresse(() => this.saveDraft(true));
      return;
    }

    if (this.form.invalid) {
      return;
    }

    const adresse =
      confirmation.statut === 'confirmee' || confirmation.statut === 'enregistree'
        ? confirmation.adresse
        : null;
    const request = this.toUpdateRequest(draft, adresse);
    const langue = this.langueAdresse();
    this.saving.set(true);
    this.continuing.set(continueAfterSave);
    this.saveSucceeded.set(false);
    this.submitError.set(null);

    this.publishApi
      .updateDraft(id, request)
      .pipe(
        switchMap(() => {
          this.draft.set({
            ...draft,
            ...request,
            identifiantAdresseBest:
              confirmation.statut === 'enregistree' ? confirmation.adresse.identifiantBest : null,
          });
          return confirmation.statut === 'confirmee'
            ? this.publishApi
                .enregistrerAdresse(id, confirmation.adresse.identifiantBest, langue)
                .pipe(
                  catchError(() => {
                    this.submitError.set('adresse');
                    return EMPTY;
                  }),
                )
            : of(null);
        }),
        switchMap((adresseEnregistree) =>
          this.workspace && !continueAfterSave
            ? this.workspace.save(id, draft.statutPublication).pipe(map(() => adresseEnregistree))
            : of(adresseEnregistree),
        ),
        returnAfterDraftSave(this.router, !continueAfterSave),
        takeUntilDestroyed(this.destroyRef),
        finalize(() => {
          this.saving.set(false);
          this.continuing.set(false);
          if (!continueAfterSave && this.confirmationAdresse().statut === 'repos') {
            this.demandeVerificationAutomatique.next();
          }
        }),
      )
      .subscribe({
        next: (adresseEnregistree) => {
          if (adresseEnregistree) {
            const { rue, numero, boite, codePostal, localite, identifiantBest } =
              adresseEnregistree;
            const champsAdresse = {
              rue,
              numero,
              boite,
              codePostal,
              localite,
              provinceId: this.trouverProvinceId(adresseEnregistree.province),
            };
            this.form.patchValue(champsAdresse, { emitEvent: false });
            this.draft.set({
              ...draft,
              ...request,
              ...champsAdresse,
              identifiantAdresseBest: identifiantBest,
            });
            this.confirmationAdresse.set({ statut: 'enregistree', adresse: adresseEnregistree });
          }
          this.form.markAsPristine();
          this.saveSucceeded.set(true);
          if (continueAfterSave) {
            void this.router.navigate(['/publier-un-bien', id, 'caracteristiques']);
          }
        },
        error: (error: unknown) => {
          if (!(error instanceof PublicationReadinessError)) this.submitError.set('brouillon');
        },
      });
  }

  private appliquerAdresseConfirmee(adresse: AdresseBest): void {
    this.form.patchValue(
      {
        rue: adresse.rue,
        numero: adresse.numero,
        boite: adresse.boite ?? '',
        codePostal: adresse.codePostal,
        localite: adresse.localite,
        provinceId: this.trouverProvinceId(adresse.province),
      },
      { emitEvent: false },
    );

    for (const controle of [
      this.form.controls.rue,
      this.form.controls.numero,
      this.form.controls.boite,
      this.form.controls.codePostal,
      this.form.controls.localite,
      this.form.controls.provinceId,
    ]) {
      controle.markAsDirty();
    }
    this.stageLocalAddress();
  }

  private trouverProvinceId(province: string | null | undefined): number | null {
    if (!province) return null;
    const provinceNormalisee = normaliserLibelle(province);
    return (
      this.provinces().find((option) => normaliserLibelle(option.libelle) === provinceNormalisee)
        ?.id ?? null
    );
  }

  private toUpdateRequest(
    draft: PropertyDraftDetail,
    adresse: AdresseEnregistree | null,
  ): UpdatePropertyDraftRequest {
    const values = this.form.getRawValue();
    const {
      id: _id,
      statutPublication: _statutPublication,
      cheminPeb: _cheminPeb,
      identifiantAdresseBest: _identifiantAdresseBest,
      ...persistedValues
    } = draft;

    return {
      ...persistedValues,
      rue: adresse?.rue ?? (values.rue ?? '').trim(),
      numero: adresse?.numero ?? (values.numero ?? '').trim(),
      boite: adresse ? adresse.boite : normaliserBoite(values.boite),
      codePostal: adresse?.codePostal ?? (values.codePostal ?? '').trim(),
      localite: adresse?.localite ?? (values.localite ?? '').trim(),
      provinceId: values.provinceId,
      adresseConfidentielle: values.adresseConfidentielle,
    };
  }
}

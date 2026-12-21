import { CurrencyPipe, DecimalPipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  linkedSignal,
  signal,
} from '@angular/core';
import { AuthSessionService } from '../../../auth/data-access/auth-session.service';

import { NotaryAssociationModalComponent } from '../../components/notary-association-modal/notary-association-modal.component';

import { NotaryAssociationSuccessModalComponent } from '../../components/notary-association-success-modal/notary-association-success-modal.component';

import { NotaryChangeContextService } from '../../data-access/notary-change-context.service';
import { NotaryChangeBannerComponent } from '../../components/notary-change-banner/notary-change-banner.component';

import type {
  NotaryEligibleFilesState,
  NotaryAssociationSelection,
  NotaryAssociationRequest,
  NotaryAssociationSubmissionState,
  NotaryAssociationReceipt,
} from '../../models/notary-association.model';

import { NOTARY_ASSOCIATION_MAX_MESSAGE_LENGTH } from '../../models/notary-association.model';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

import { AvatarComponent } from '../../../../shared/ui/avatar/avatar.component';
import { ActionButtonComponent } from '../../../../shared/ui/action-button/action-button.component';
import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';
import { EmptyStateComponent } from '../../../../shared/ui/empty-state/empty-state.component';

import { AvisStarsComponent } from '../../../../shared/avis/components/avis-stars/avis-stars.component';
import { AvisRatingBadgeComponent } from '../../../../shared/avis/components/avis-rating-badge/avis-rating-badge.component';
import { NotaryReviewsSectionComponent } from '../../components/notary-reviews-section/notary-reviews-section.component';

import { NotaryLocationMapComponent } from '../../components/notary-location-map/notary-location-map.component';

import type { NotaryDetailState } from '../../models/notary-detail.model';
import { NotariesApiService } from '../../data-access/notaries-api.service';
import { catchError, map, of, startWith, switchMap } from 'rxjs';

@Component({
  selector: 'app-notary-detail',
  standalone: true,
  imports: [
    CurrencyPipe,
    DecimalPipe,
    RouterLink,
    TranslatePipe,
    AvatarComponent,
    ActionButtonComponent,
    AlertComponent,
    LoadingStateComponent,
    EmptyStateComponent,
    AvisStarsComponent,
    AvisRatingBadgeComponent,
    NotaryReviewsSectionComponent,
    NotaryLocationMapComponent,
    NotaryAssociationModalComponent,
    NotaryAssociationSuccessModalComponent,
    NotaryChangeBannerComponent,
  ],
  providers: [NotaryChangeContextService],
  templateUrl: './notary-detail.component.html',
  styleUrl: './notary-detail.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotaryDetailComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);

  private readonly notariesApiService = inject(NotariesApiService);

  readonly authSession = inject(AuthSessionService);

  readonly change = inject(NotaryChangeContextService);

  private readonly routeParams = toSignal(this.route.paramMap, {
    initialValue: this.route.snapshot.paramMap,
  });

  readonly notaryId = computed(() => this.routeParams().get('id')?.trim() ?? '');

  private readonly associationScope = computed(() => ({
    notaryId: this.notaryId(),
    userId: this.authSession.user()?.id ?? null,
    changeMode: this.change.active(),
    changeFileId: this.change.fileId(),
  }));

  readonly associationOpen = linkedSignal({
    source: this.associationScope,
    computation: () => false,
  });

  readonly associationFiles = computed<NotaryEligibleFilesState>(() => {
    if (!this.change.active()) {
      return this.eligibleFilesState();
    }

    const context = this.change.context();

    if (!context) {
      return { status: 'idle' };
    }

    return {
      status: 'success',
      items: [context.file],
    };
  });

  readonly associationSelection = linkedSignal({
    source: this.associationScope,
    computation: (): NotaryAssociationSelection | null => null,
  });

  readonly associationSubmissionEnabled = computed(() => !this.change.active());

  readonly associationSubmissionRequest = linkedSignal({
    source: this.associationScope,
    computation: (): NotaryAssociationRequest | null => null,
  });

  readonly associationSubmissionState = linkedSignal({
    source: this.associationScope,
    computation: (): NotaryAssociationSubmissionState => 'idle',
  });

  readonly associationReceipt = linkedSignal({
    source: this.associationScope,
    computation: (): NotaryAssociationReceipt | null => null,
  });

  readonly associationFileRoute = linkedSignal({
    source: this.associationScope,
    computation: (): string[] | null => null,
  });

  readonly associationEmailNotificationsEnabled = signal(false);

  private readonly filesLoadRevision = signal(0);

  readonly eligibleFilesRequest = computed(() => {
    const user = this.authSession.user();
    const notary = this.notary();

    if (
      !this.associationOpen() ||
      !this.authSession.isAuthenticated() ||
      !user ||
      !notary ||
      this.change.active()
    ) {
      return null;
    }

    return {
      userId: user.id,
      notaryId: notary.id,
      revision: this.filesLoadRevision(),
    };
  });

  private readonly detailRevision = signal(0);
  private readonly detailRequest = computed(() => ({
    id: this.notaryId(),
    revision: this.detailRevision(),
  }));

  readonly isOwnNotaryProfile = computed(() => {
    const id = this.notaryId();
    return Boolean(id) && this.authSession.user()?.id === id;
  });

  reloadNotary(): void {
    this.detailRevision.update((n) => n + 1);
  }

  readonly state = toSignal(
    toObservable(this.detailRequest).pipe(
      switchMap(({ id }) => {
        if (!id) {
          return of<NotaryDetailState>({
            status: 'not-found',
          });
        }

        return this.notariesApiService.getNotaryById(id).pipe(
          map((notary): NotaryDetailState => ({
            status: 'success',
            notary,
          })),
          catchError((error) => {
            console.error('Erreur lors de la récupération du notaire', error);

            return of<NotaryDetailState>({
              status: error.status === 404 ? 'not-found' : 'error',
            });
          }),
          startWith<NotaryDetailState>({
            status: 'loading',
          }),
        );
      }),
    ),
    {
      initialValue: { status: 'loading' } as NotaryDetailState,
    },
  );

  readonly notary = computed(() => {
    const state = this.state();

    return state.status === 'success' && state.notary.id === this.notaryId() ? state.notary : null;
  });

  readonly eligibleFilesState = toSignal(
    toObservable(this.eligibleFilesRequest).pipe(
      switchMap((request) => {
        if (!request) {
          return of<NotaryEligibleFilesState>({ status: 'idle' });
        }

        return this.notariesApiService.getFavoriteProperty().pipe(
          map((items): NotaryEligibleFilesState => ({ status: 'success', items })),
          catchError((error) => {
            console.error('Erreur lors de la récupération des biens favoris', error);
            return of<NotaryEligibleFilesState>({ status: 'error' });
          }),
          startWith<NotaryEligibleFilesState>({ status: 'loading' }),
        );
      }),
    ),
    { initialValue: { status: 'idle' } as NotaryEligibleFilesState },
  );

  readonly location = computed(() => {
    const notary = this.notary();

    return [...new Set([notary?.city, notary?.province].filter(Boolean))].join(' · ');
  });

  readonly address = computed(() => {
    const notary = this.notary();

    if (!notary) {
      return '';
    }

    const street = [notary.street, notary.number].filter(Boolean).join(' ');

    const fullStreet = [street, notary.box].filter(Boolean).join(' / ');

    const city = [notary.postalCode, notary.city].filter(Boolean).join(' ');

    return [fullStreet, city].filter(Boolean).join(', ');
  });

  readonly languages = computed(() => [
    ...new Set(
      this.notary()
        ?.languages.map((language) => language.trim().toUpperCase())
        .filter(Boolean) ?? [],
    ),
  ]);

  readonly rating = computed(() => {
    const notary = this.notary();
    const rating = notary?.reviewSummary?.averageRating ?? notary?.rating;

    return typeof rating === 'number' && Number.isFinite(rating) && rating >= 0 && rating <= 5
      ? rating
      : null;
  });

  readonly contactHref = computed(() => {
    const email = this.notary()?.email?.trim();

    return email && /^[^\s@?&#]+@[^\s@?&#]+$/.test(email) ? `mailto:${email}` : null;
  });

  readonly phoneHref = computed(() => {
    const phone = this.notary()?.phone?.replace(/[\s().-]/g, '');

    return phone && /^\+?\d+$/.test(phone) ? `tel:${phone}` : null;
  });

  readonly coordinates = computed(() => {
    const latitude = this.notary()?.latitude;
    const longitude = this.notary()?.longitude;

    return typeof latitude === 'number' &&
      typeof longitude === 'number' &&
      Number.isFinite(latitude) &&
      Number.isFinite(longitude) &&
      Math.abs(latitude) <= 90 &&
      Math.abs(longitude) <= 180
      ? { latitude, longitude }
      : null;
  });

  readonly directionsHref = computed(() => {
    const coordinates = this.coordinates();

    const destination = coordinates
      ? `${coordinates.latitude},${coordinates.longitude}`
      : this.address()
        ? `${this.address()}, Belgique`
        : '';

    if (!destination) {
      return null;
    }

    return (
      'https://www.google.com/maps/dir/?api=1' + `&destination=${encodeURIComponent(destination)}`
    );
  });

  readonly accessInformation = computed(() => {
    const notary = this.notary();

    return [
      {
        icon: 'local_parking',
        titleKey: 'notaries.detail.parking',
        description: notary?.parkingInformation,
      },
      {
        icon: 'directions_bus',
        titleKey: 'notaries.detail.transport',
        description: notary?.transportInformation,
      },
      {
        icon: 'accessible',
        titleKey: 'notaries.detail.accessibility',
        description: notary?.accessibilityInformation,
      },
    ].filter((item) => Boolean(item.description?.trim()));
  });

  openAssociation(): void {
    if (!this.notary() || this.associationOpen() || !this.change.canChoose(this.notaryId())) {
      return;
    }

    this.associationSelection.set(null);
    this.associationSubmissionRequest.set(null);
    this.associationSubmissionState.set('idle');
    this.associationReceipt.set(null);
    this.associationFileRoute.set(null);

    this.filesLoadRevision.update((value) => value + 1);
    this.associationOpen.set(true);
  }

  closeAssociation(): void {
    if (this.associationSubmissionState() === 'submitting') {
      return;
    }

    if (this.change.active() && this.associationSubmissionState() === 'uncertain') {
      this.change.retry();
    }

    this.associationOpen.set(false);
    this.associationSelection.set(null);
    this.associationSubmissionRequest.set(null);
    this.associationSubmissionState.set('idle');
    this.associationReceipt.set(null);
    this.associationFileRoute.set(null);
  }

  retryEligibleFiles(): void {
    if (this.change.active()) {
      this.closeAssociation();
      this.change.retry();
      return;
    }

    if (this.authSession.status() === 'error') {
      this.authSession.refresh();
      return;
    }

    if (!this.eligibleFilesRequest()) {
      return;
    }

    this.associationSelection.set(null);
    this.filesLoadRevision.update((value) => value + 1);
  }

  onAssociationSelection(selection: NotaryAssociationSelection): void {
    const state = this.associationFiles();

    if (
      !this.associationOpen() ||
      !this.authSession.isAuthenticated() ||
      selection.notaryId !== this.notary()?.id ||
      !this.change.canChoose(selection.notaryId) ||
      state.status !== 'success' ||
      !state.items.some((file) => file.id === selection.fileId)
    ) {
      return;
    }

    this.associationSelection.set(selection);
  }

  onAssociationSubmit(request: NotaryAssociationRequest): void {
    const filesState = this.associationFiles();
    const selection = this.associationSelection();
    const submissionState = this.associationSubmissionState();
    const changeContext = this.change.context();

    if (
      !this.associationSubmissionEnabled() ||
      !this.associationOpen() ||
      !this.authSession.isAuthenticated() ||
      !this.authSession.user()?.email?.trim() ||
      submissionState === 'submitting' ||
      submissionState === 'uncertain' ||
      submissionState === 'success' ||
      request.notaryId !== this.notary()?.id ||
      !this.change.canChoose(request.notaryId) ||
      selection?.notaryId !== request.notaryId ||
      selection?.fileId !== request.fileId ||
      filesState.status !== 'success' ||
      !filesState.items.some((file) => file.id === request.fileId) ||
      (request.message?.length ?? 0) > NOTARY_ASSOCIATION_MAX_MESSAGE_LENGTH
    ) {
      return;
    }

    if (this.change.active() && (!changeContext || changeContext.file.id !== request.fileId)) {
      return;
    }

    this.associationSubmissionState.set('submitting');

    const submission: NotaryAssociationRequest = {
      notaryId: request.notaryId,
      fileId: request.fileId,
      message: request.message?.trim() || null,
    };
    this.associationSubmissionRequest.set(submission);

    this.notariesApiService.createAssociationRequest(submission)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (receipt) => this.completeAssociationSubmission(submission, receipt),
        error: (error) => {
          console.error('Erreur lors de l’envoi de la demande au notaire', error);
          this.failAssociationSubmission(submission, error.status === 409 ? 'conflict' : 'error');
        },
      });
  }

  completeAssociationSubmission(
    request: NotaryAssociationRequest,
    receipt: NotaryAssociationReceipt,
  ): void {
    if (
      !this.associationOpen() ||
      !this.authSession.isAuthenticated() ||
      this.associationSubmissionState() !== 'submitting' ||
      this.associationSubmissionRequest() !== request
    ) {
      return;
    }

    if (
      receipt.status !== 'pending' ||
      !receipt.requestId.trim() ||
      receipt.notaryId !== request.notaryId ||
      receipt.fileId !== request.fileId ||
      !receipt.notaryName.trim() ||
      !receipt.fileTitle.trim() ||
      Number.isNaN(Date.parse(receipt.submittedAtUtc))
    ) {
      this.failAssociationSubmission(request, 'uncertain');
      return;
    }

    this.associationReceipt.set(receipt);
    this.associationSubmissionState.set('success');
    this.associationSubmissionRequest.set(null);

    if (request.previousNotaryId) {
      this.change.markPending();
    }
  }

  failAssociationSubmission(
    request: NotaryAssociationRequest,
    outcome: 'error' | 'uncertain' | 'conflict',
  ): void {
    if (
      !this.associationOpen() ||
      this.associationSubmissionState() !== 'submitting' ||
      this.associationSubmissionRequest() !== request
    ) {
      return;
    }

    this.associationReceipt.set(null);
    this.associationSubmissionState.set(outcome);
    this.associationSubmissionRequest.set(null);
  }
}

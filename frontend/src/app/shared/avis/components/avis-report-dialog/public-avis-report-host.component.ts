import { ChangeDetectionStrategy, Component, inject, output, signal } from '@angular/core';
import { Router } from '@angular/router';

import { AuthSessionService } from '../../../../features/auth/data-access/auth-session.service';
import { RETURN_URL_QUERY_PARAM } from '../../../../features/auth/data-access/post-login-redirect.service';
import { AlertComponent } from '../../../ui/alert/alert.component';
import { Avis } from '../../models/avis.model';
import { AvisReportRequest } from '../../models/avis-report.model';
import { AvisService } from '../../services/avis.service';
import { AvisReportDialogComponent } from './avis-report-dialog.component';

/**
 * Orchestrateur léger du signalement d'un avis côté public (US 9.3) :
 * redirige vers la connexion si anonyme, ouvre la fenêtre partagée sinon,
 * affiche la confirmation accessible (`aria-live`) et rend le focus au bouton d'origine.
 */
@Component({
  selector: 'app-public-avis-report-host',
  standalone: true,
  imports: [AlertComponent, AvisReportDialogComponent],
  template: `
    <div class="avis-report-feedback" aria-live="polite">
      @if (feedback(); as message) {
        <app-alert [titleKey]="message.key" [tone]="message.tone" />
      }
    </div>

    @if (activeReview(); as review) {
      <app-avis-report-dialog
        [review]="review"
        [submitReport]="submitForReview"
        (closed)="close()"
        (reported)="onReported(review.id)"
        (alreadyReported)="onAlreadyReported(review.id)"
        (unavailable)="onUnavailable()"
      />
    }
  `,
  styles: `
    .avis-report-feedback:not(:empty) {
      margin-bottom: 16px;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PublicAvisReportHostComponent {
  private readonly avisService = inject(AvisService);
  private readonly authSession = inject(AuthSessionService);
  private readonly router = inject(Router);

  readonly reported = output<number>();
  readonly unavailable = output<void>();

  readonly activeReview = signal<Avis | null>(null);
  readonly feedback = signal<{ key: string; tone: 'success' | 'neutral' } | null>(null);

  private triggerElement: HTMLElement | null = null;

  readonly submitForReview = (request: AvisReportRequest) => {
    const review = this.activeReview();
    return this.avisService.reportReview(review!.id, request);
  };

  /** Ouvre le signalement pour un avis public, ou renvoie vers la connexion si l'utilisateur est anonyme. */
  openFor(avis: Avis): void {
    if (!this.authSession.isAuthenticated()) {
      void this.router.navigate(['/login'], {
        queryParams: { [RETURN_URL_QUERY_PARAM]: this.router.url },
      });
      return;
    }

    if (avis.reportedByCurrentUser) {
      this.feedback.set({ key: 'reviewReport.errors.AVIS_ALREADY_REPORTED', tone: 'neutral' });
      return;
    }

    this.triggerElement = document.activeElement instanceof HTMLElement ? document.activeElement : null;
    this.feedback.set(null);
    this.activeReview.set(avis);
  }

  close(): void {
    this.activeReview.set(null);
    this.restoreFocus();
  }

  onReported(avisId: number): void {
    this.activeReview.set(null);
    this.feedback.set({ key: 'reviewReport.success', tone: 'success' });
    this.reported.emit(avisId);
    this.restoreFocus();
  }

  onAlreadyReported(avisId: number): void {
    this.reported.emit(avisId);
  }

  onUnavailable(): void {
    this.unavailable.emit();
  }

  private restoreFocus(): void {
    const element = this.triggerElement;
    this.triggerElement = null;
    if (element && element.isConnected && !element.hasAttribute('disabled')) {
      queueMicrotask(() => element.focus({ preventScroll: true }));
    }
  }
}

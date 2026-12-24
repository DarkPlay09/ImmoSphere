import { HttpClient } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { EMPTY, expand, switchMap, timer } from 'rxjs';
import { environment } from '../../../../../../environments/environments';
import { AlertComponent } from '../../../../shared/ui/alert/alert.component';

interface Attempt {
  id: string;
  etat: 'attente' | 'paye' | 'expire' | 'echec' | 'a_verifier';
  renouvellement: boolean;
  peutFermer: boolean;
}

type Notice =
  | 'checking'
  | 'waiting'
  | 'cancelled'
  | 'activated'
  | 'renewed'
  | 'expired'
  | 'failed'
  | 'review'
  | 'unavailable'
  | 'closing'
  | 'closeFailed';

@Component({
  selector: 'app-subscription-payment-return',
  imports: [AlertComponent, TranslatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './subscription-payment-return.component.html',
  styles: `
    :host:empty {
      display: none;
    }
    .actions {
      display: flex;
      flex-wrap: wrap;
      gap: 12px;
    }
    button {
      padding: 6px 0;
      border: 0;
      background: transparent;
      font: inherit;
      color: inherit;
      font-weight: 700;
      text-decoration: underline;
      cursor: pointer;
    }
  `,
})
export class SubscriptionPaymentReturnComponent implements OnInit {
  readonly agency = input.required<boolean>();
  readonly confirmed = output<void>();
  readonly notice = signal<Notice | null>(null);
  readonly busy = signal(false);
  readonly canClose = signal(false);
  readonly key = 'agencyManagement.subscription.paymentReturn.';
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly http = inject(HttpClient);
  private readonly destroyRef = inject(DestroyRef);
  private readonly url = environment.apiUrl + '/api/stripe/tentatives';
  private readonly options = {
    withCredentials: environment.authSessionCookiesEnabled,
    timeout: 8000,
  };
  private id: string | null = null;

  ngOnInit(): void {
    const params = this.route.snapshot.queryParamMap;
    const mode = params.get('stripe');
    if (mode === 'retour' || mode === 'annule') {
      void this.router.navigate([], {
        relativeTo: this.route,
        replaceUrl: true,
        preserveFragment: true,
        queryParamsHandling: 'merge',
        queryParams: { stripe: null, tentative: null },
      });
      const id = params.get('tentative');
      if (!id || !/^[a-f0-9]{32}$/i.test(id)) {
        this.notice.set('unavailable');
        return;
      }
      this.id = id;
      this.check(mode === 'retour', mode === 'annule');
    } else {
      this.check(false);
    }
  }

  check(poll = true, cancelled = false): void {
    if (this.busy()) return;
    this.busy.set(true);
    this.canClose.set(false);
    const explicit = this.id !== null;
    if (explicit) this.notice.set('checking');
    const read = () =>
      this.http.get<Attempt | null>(this.url, {
        ...this.options,
        params: { agence: this.agency(), ...(this.id ? { tentative: this.id } : {}) },
      });
    read()
      .pipe(
        expand((attempt, index) =>
          poll && attempt?.etat === 'attente' && index < 7
            ? timer(2000).pipe(switchMap(read))
            : EMPTY,
        ),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (attempt) => {
          if (!attempt) {
            this.notice.set(explicit ? 'unavailable' : null);
            return;
          }
          this.id = attempt.id;
          this.show(attempt, cancelled);
        },
        error: () => {
          this.busy.set(false);
          this.notice.set(explicit ? 'unavailable' : null);
        },
        complete: () => this.busy.set(false),
      });
  }

  closeSession(): void {
    if (this.busy() || !this.canClose() || !this.id) return;
    this.busy.set(true);
    this.notice.set('closing');
    this.http
      .post<Attempt>(
        this.url + '/' + encodeURIComponent(this.id) + '/fermer',
        {},
        {
          ...this.options,
          params: { agence: this.agency() },
        },
      )
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (attempt) => {
          this.busy.set(false);
          this.show(attempt, false);
        },
        error: () => {
          this.busy.set(false);
          this.canClose.set(false);
          this.notice.set('closeFailed');
        },
      });
  }

  private show(attempt: Attempt, cancelled: boolean): void {
    this.canClose.set(attempt.etat === 'attente' && attempt.peutFermer);
    switch (attempt.etat) {
      case 'attente':
        this.notice.set(cancelled ? 'cancelled' : 'waiting');
        break;
      case 'paye':
        this.notice.set(attempt.renouvellement ? 'renewed' : 'activated');
        this.confirmed.emit();
        break;
      case 'expire':
        this.notice.set('expired');
        break;
      case 'echec':
        this.notice.set('failed');
        break;
      case 'a_verifier':
        this.notice.set('review');
        break;
      default:
        this.notice.set('unavailable');
    }
  }
}

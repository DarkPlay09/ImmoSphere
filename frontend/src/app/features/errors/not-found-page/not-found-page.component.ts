import { Location } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

@Component({
  selector: 'app-not-found-page',
  imports: [RouterLink, TranslatePipe],
  templateUrl: './not-found-page.component.html',
  styleUrl: './not-found-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotFoundPageComponent {
  private readonly location = inject(Location);
  private readonly router = inject(Router);
  private readonly navigation = this.router.currentNavigation() ?? this.router.lastSuccessfulNavigation();

  protected readonly canGoBack = Boolean(
    this.navigation?.previousNavigation &&
    this.navigation.trigger === 'imperative' &&
    !this.navigation.extras.replaceUrl &&
    !this.navigation.extras.skipLocationChange,
  );

  protected goBack(): void {
    this.location.back();
  }
}

import { ChangeDetectionStrategy, Component, inject, isDevMode, signal } from '@angular/core';

import { HttpClient } from '@angular/common/http';

@Component({
  selector: 'app-school-footer',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,

  template: `
    @if (version()) {
      <div class="school-footer">
        <span>{{ 'version()' }}</span>

        <span class="school-footer__subtitle"> Projet Scolaire HELMo </span>
        <span class="school-footer__subtitle">
        Cursus Informatique orientation développement d'applications : UE44
      </span>
      </div>
    }
  `,

  styles: [
    `
      .school-footer {
        display: flex;
        flex-direction: column;
        align-items: center;
        justify-content: center;
        gap: 5px;
        padding: 14px 20px;

        background-color: #231e2b;
        color: #ddd4e3;

        font-size: 12px;
        text-align: center;
      }

      .school-footer span {
        font-family: 'Inter',serif;
        font-style: normal;
        font-weight: 600;
      }

      .school-footer__subtitle {
        color: #a89bac;
        font-size: 11px;
      }
    `,
  ],
})
export class SchoolFooterComponent {
  private readonly http = inject(HttpClient);

  readonly version = signal<string | null>(null);

  constructor() {
    // Ne pas afficher ce footer en développement.
    if (isDevMode()) {
      return;
    }

    this.http.get<{ version: string }>('/version.json').subscribe({
      next: (response) => {
        this.version.set(response.version);
      },

      error: () => {
        // Ne pas afficher le footer si la version est absente.
        this.version.set(null);
      },
    });
  }
}

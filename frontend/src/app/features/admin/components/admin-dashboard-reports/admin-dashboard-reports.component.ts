import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

import type { RecentReport, RecentReportType } from '../../models/admin-content.model';
import { formatShortDate, reasonLabelKey } from '../../pages/admin-moderation-view';

interface ReportTypeView {
  readonly route: string;
  readonly queryParams?: Readonly<Record<string, string>>;
  readonly icon: { readonly src: string; readonly width: number; readonly height: number };
}

/** Page de modération et icône associées à chaque type de signalement. */
const REPORT_TYPES: Readonly<Record<RecentReportType, ReportTypeView>> = {
  annonce: {
    route: '/admin/listings',
    queryParams: { tab: 'reported' },
    icon: { src: 'icons/admin/stat-reported-listings.svg', width: 11, height: 13 },
  },
  avis: {
    route: '/admin/reported-reviews',
    icon: { src: 'icons/admin/stat-reported-reviews.svg', width: 15, height: 15 },
  },
  utilisateur: {
    route: '/admin/users',
    icon: { src: 'icons/admin/stat-reported-users.svg', width: 15, height: 13 },
  },
};

/**
 * Bloc « Signalements récents » du tableau de bord (maquette 323:2597) :
 * derniers signalements en attente, tous types confondus, avec un lien vers la page de modération.
 */
@Component({
  selector: 'app-admin-dashboard-reports',
  standalone: true,
  imports: [RouterLink, TranslatePipe],
  templateUrl: './admin-dashboard-reports.component.html',
  styleUrl: './admin-dashboard-reports.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminDashboardReportsComponent {
  readonly reports = input.required<readonly RecentReport[]>();
  readonly total = input.required<number>();
  readonly language = input.required<string>();

  view(report: RecentReport): ReportTypeView {
    return REPORT_TYPES[report.type];
  }

  reasonKey(report: RecentReport): string {
    return reasonLabelKey(report.motif);
  }

  date(report: RecentReport): string | null {
    return formatShortDate(report.dateSignalementUtc, this.language());
  }
}

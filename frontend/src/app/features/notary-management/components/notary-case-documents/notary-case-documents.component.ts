import {
  ChangeDetectionStrategy,
  Component,
  computed,
  input,
  linkedSignal,
  output,
  TemplateRef,
  viewChild,
} from '@angular/core';

import { TranslatePipe } from '@ngx-translate/core';

import { SectionCardComponent } from '../../../../shared/ui/section-card/section-card.component';

import { ActionButtonComponent } from '../../../../shared/ui/action-button/action-button.component';

import { DataTableComponent } from '../../../../shared/ui/data-table/data-table.component';

import { StatusBadgeComponent } from '../../../../shared/ui/status-badge/status-badge.component';

import type {
  DataTableColumn,
  DataTableCellContext,
} from '../../../../shared/ui/data-table/data-table.model';

import type { NotaryCaseDetail } from '../../models/notary-case-detail.model';

import type {
  NotaryCaseDocument,
  NotaryCaseDocumentAction,
  NotaryCaseDocumentCommand,
} from '../../models/notary-case-documents.model';

import {
  formatDocumentSize,
  formatDocumentType,
} from '../../pages/notary-dashboard/notary-dashboard-view';

import { formatClientAssociationDate } from '../../pages/notary-clients/notary-clients-view';

import {
  NOTARY_CASE_DOCUMENTS_KEYS,
  NOTARY_CASE_DOCUMENTS_ICONS,
  caseDocumentTone,
  caseDocumentCategoryKey,
  selectedCaseDocumentIds,
  updateCaseDocumentSelection,
  buildCaseDocumentCommand,
} from './notary-case-documents-view';

type DocumentCell = DataTableCellContext<NotaryCaseDocument>;

@Component({
  selector: 'app-notary-case-documents',

  standalone: true,

  imports: [
    TranslatePipe,
    SectionCardComponent,
    ActionButtonComponent,
    DataTableComponent,
    StatusBadgeComponent,
  ],

  templateUrl: './notary-case-documents.component.html',

  styleUrl: './notary-case-documents.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotaryCaseDocumentsComponent {
  readonly keys = NOTARY_CASE_DOCUMENTS_KEYS;

  readonly icons = NOTARY_CASE_DOCUMENTS_ICONS;

  // ==========================================
  // DONNÉES FOURNIES PAR LA PAGE PARENTE
  // ==========================================

  readonly caseData = input<NotaryCaseDetail | null>(null);

  readonly preview = input(false);

  readonly locale = input('fr-BE');

  // ==========================================
  // DISPONIBILITÉ DES ACTIONS
  // ==========================================

  readonly downloadsAvailable = input(false);

  readonly emailAvailable = input(false);

  readonly pending = input(false);

  readonly actionRequested = output<NotaryCaseDocumentCommand>();

  // ==========================================
  // DOSSIER ET DOCUMENTS ACCESSIBLES
  // ==========================================

  readonly caseId = computed(() => {
    const data = this.caseData();

    if (this.preview() || !data || data.associationStatus !== 'accepted') {
      return null;
    }

    return data.id;
  });

  readonly documents = computed(() =>
    this.caseId() ? (this.caseData()?.documents ?? null) : null,
  );

  readonly rows = computed<readonly NotaryCaseDocument[]>(() => this.documents() ?? []);

  readonly hasDocuments = computed(() => this.rows().length > 0);

  // ==========================================
  // FORMATAGE DES INFORMATIONS
  // ==========================================

  readonly documentType = formatDocumentType;

  readonly documentSize = (value: number | null): string =>
    formatDocumentSize(
      value,

      this.locale(),
    );

  readonly documentDate = (value: string | null): string =>
    formatClientAssociationDate(
      value,

      this.locale(),
    );

  readonly categoryTone = caseDocumentTone;

  readonly categoryKey = caseDocumentCategoryKey;

  // ==========================================
  // SÉLECTION DES DOCUMENTS
  // ==========================================

  private readonly selection = linkedSignal<ReadonlySet<string>>(() => {
    this.caseId();

    this.documents();

    return new Set<string>();
  });

  readonly selectedIds = computed(() =>
    selectedCaseDocumentIds(
      this.rows(),

      this.selection(),
    ),
  );

  readonly selectedCount = computed(() => this.selectedIds().length);

  readonly allSelected = computed(
    () => this.hasDocuments() && this.rows().every((document) => this.selection().has(document.id)),
  );

  readonly partiallySelected = computed(() => this.selectedCount() > 0 && !this.allSelected());

  isSelected(documentId: string): boolean {
    return this.selection().has(documentId);
  }

  toggleDocument(
    documentId: string,

    checked: boolean,
  ): void {
    if (this.preview() || this.pending() || !this.caseId()) {
      return;
    }

    this.selection.update((current) =>
      updateCaseDocumentSelection(
        this.rows(),

        current,

        documentId,

        checked,
      ),
    );
  }

  toggleAll(checked: boolean): void {
    if (this.preview() || this.pending() || !this.caseId()) {
      return;
    }

    this.selection.set(
      checked ? new Set(this.rows().map((document) => document.id)) : new Set<string>(),
    );
  }

  // ==========================================
  // TÉLÉCHARGEMENTS ET ENVOI PAR E-MAIL
  // ==========================================

  readonly canDownload = computed(
    () => !this.preview() && !this.pending() && this.caseId() !== null && this.downloadsAvailable(),
  );

  readonly canDownloadSelection = computed(() => this.canDownload() && this.selectedCount() > 0);

  readonly canEmailSelection = computed(
    () =>
      !this.preview() &&
      !this.pending() &&
      this.caseId() !== null &&
      this.emailAvailable() &&
      this.selectedCount() > 0,
  );

  downloadDocument(documentId: string): void {
    this.requestAction(
      'download',

      [documentId],

      this.canDownload(),
    );
  }

  downloadSelection(): void {
    this.requestAction(
      'download',

      this.selectedIds(),

      this.canDownloadSelection(),
    );
  }

  emailSelection(): void {
    this.requestAction(
      'email',

      this.selectedIds(),

      this.canEmailSelection(),
    );
  }

  private requestAction(
    action: NotaryCaseDocumentAction,

    documentIds: readonly string[],

    available: boolean,
  ): void {
    const command = buildCaseDocumentCommand(
      this.caseId(),

      this.rows(),

      documentIds,

      action,

      available,
    );

    if (command) {
      this.actionRequested.emit(command);
    }
  }

  // ==========================================
  // ÉTATS DU TABLEAU
  // ==========================================

  readonly emptyTitleKey = computed(() =>
    this.documents() === null ? `${this.keys}.unavailable` : `${this.keys}.empty`,
  );

  readonly emptyDescriptionKey = computed(() =>
    this.documents() === null
      ? `${this.keys}.unavailableDescription`
      : `${this.keys}.emptyDescription`,
  );

  // ==========================================
  // IDENTIFIANT DES LIGNES
  // ==========================================

  readonly rowKey = (document: NotaryCaseDocument): string => document.id;

  // ==========================================
  // TEMPLATES DES CELLULES
  // ==========================================

  private readonly selectionHeader = viewChild<TemplateRef<unknown>>('selectionHeader');

  private readonly selectionCell = viewChild<TemplateRef<DocumentCell>>('selectionCell');

  private readonly documentCell = viewChild<TemplateRef<DocumentCell>>('documentCell');

  private readonly categoryCell = viewChild<TemplateRef<DocumentCell>>('categoryCell');

  private readonly dateCell = viewChild<TemplateRef<DocumentCell>>('dateCell');

  private readonly formatCell = viewChild<TemplateRef<DocumentCell>>('formatCell');

  private readonly actionsCell = viewChild<TemplateRef<DocumentCell>>('actionsCell');

  // ==========================================
  // COLONNES DU TABLEAU
  // ==========================================

  readonly columns = computed<readonly DataTableColumn<NotaryCaseDocument>[]>(() => [
    {
      id: 'selection',

      labelKey: `${this.keys}.selectAll`,

      width: '48px',

      align: 'center',

      headerTemplate: this.selectionHeader() ?? null,

      template: this.selectionCell() ?? null,
    },
    {
      id: 'document',

      labelKey: `${this.keys}.table.document`,

      template: this.documentCell() ?? null,
    },
    {
      id: 'category',

      labelKey: `${this.keys}.table.type`,

      template: this.categoryCell() ?? null,
    },
    {
      id: 'date',

      labelKey: `${this.keys}.table.addedAt`,

      width: '110px',

      template: this.dateCell() ?? null,
    },
    {
      id: 'format',

      labelKey: `${this.keys}.table.formatSize`,

      width: '120px',

      template: this.formatCell() ?? null,
    },
    {
      id: 'actions',

      labelKey: `${this.keys}.table.actions`,

      width: '80px',

      align: 'center',

      template: this.actionsCell() ?? null,
    },
  ]);
}

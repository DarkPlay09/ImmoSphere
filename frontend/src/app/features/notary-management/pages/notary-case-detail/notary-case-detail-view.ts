import type {
  NotaryCaseDetail,
  NotaryCaseDetailState,
  NotaryCaseDetailTab,
} from '../../models/notary-case-detail.model';

// ==========================================
// CONFIGURATION
// ==========================================

export const NOTARY_CASE_DETAIL_KEYS = 'notaryManagement.cases.detail';

export const NOTARY_CASE_DETAIL_ICONS = 'icons/notary-case-detail';

// ==========================================
// ONGLETS
// ==========================================

export interface NotaryCaseDetailTabItem {
  id: NotaryCaseDetailTab;

  labelKey: string;

  iconSrc: string;

  activeIconSrc: string;

  count: number | null;
}

type TabDefinition = Omit<NotaryCaseDetailTabItem, 'count'>;

const TABS: readonly TabDefinition[] = [
  {
    id: 'information',

    labelKey: `${NOTARY_CASE_DETAIL_KEYS}.tabs.information`,

    iconSrc: `${NOTARY_CASE_DETAIL_ICONS}/information.svg`,

    activeIconSrc: `${NOTARY_CASE_DETAIL_ICONS}/information-active.svg`,
  },
  {
    id: 'parties',

    labelKey: `${NOTARY_CASE_DETAIL_KEYS}.tabs.parties`,

    iconSrc: `${NOTARY_CASE_DETAIL_ICONS}/parties.svg`,

    activeIconSrc: `${NOTARY_CASE_DETAIL_ICONS}/parties-active.svg`,
  },
  {
    id: 'documents',

    labelKey: `${NOTARY_CASE_DETAIL_KEYS}.tabs.documents`,

    iconSrc: `${NOTARY_CASE_DETAIL_ICONS}/documents.svg`,

    activeIconSrc: `${NOTARY_CASE_DETAIL_ICONS}/documents-active.svg`,
  },
];

// ==========================================
// VALIDATION DE L'ONGLET
// ==========================================

export function resolveNotaryCaseTab(value: string | null): NotaryCaseDetailTab {
  switch (value) {
    case 'parties':
      return 'parties';

    case 'documents':
      return 'documents';

    default:
      return 'information';
  }
}

// ==========================================
// COMPTEURS DES ONGLETS
// ==========================================

export function notaryCaseDetailTabs(item: NotaryCaseDetail | null): NotaryCaseDetailTabItem[] {
  return TABS.map((tab) => ({
    ...tab,

    count:
      tab.id === 'parties'
        ? (item?.partyCount ?? null)
        : tab.id === 'documents'
          ? (item?.documentCount ?? null)
          : null,
  }));
}

// ==========================================
// VÉRIFICATION DES DONNÉES AFFICHÉES
// ==========================================

export function resolveNotaryCaseDetailState(
  state: NotaryCaseDetailState,

  caseId: string | null,

  preview: boolean,
): NotaryCaseDetailState {
  if (preview || !caseId) {
    return { status: 'unavailable' };
  }

  switch (state.status) {
    case 'loaded':
      return state.data.id === caseId && state.data.associationStatus === 'accepted'
        ? state
        : { status: 'unavailable' };

    case 'loading':
    case 'error':
      return state.caseId === caseId ? state : { status: 'unavailable' };

    default:
      return { status: 'unavailable' };
  }
}

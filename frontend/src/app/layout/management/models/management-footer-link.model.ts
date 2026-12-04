export interface ManagementFooterLink {
  id: string;
  labelKey: string;
  /** Sans route, le libellé est affiché sans lien, comme dans le pied de page public. */
  route: string | null;
}

/** Liens légaux du pied de page (maquette 336:6292) ; leurs pages n'existent pas encore côté public. */
export const MANAGEMENT_FOOTER_LINKS: readonly ManagementFooterLink[] = [
  { id: 'legal', labelKey: 'management.footer.legal', route: null },
  { id: 'privacy', labelKey: 'management.footer.privacy', route: null },
];

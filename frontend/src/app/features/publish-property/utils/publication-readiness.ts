export class PublicationReadinessError extends Error {
  constructor(readonly fields: readonly string[]) {
    super('Incomplete listing');
  }
}

export function missingFieldLabelKey(field: string): string {
  return `publishProperty.publicationStep.readiness.fields.${field}`;
}

export function missingFieldStepKey(field: string): string {
  if (field === 'typeBien' || field === 'typeTransaction') return 'publishProperty.progress.property';
  if (field.startsWith('adresse.')) return 'publishProperty.progress.location';
  if (field === 'surface' || field === 'typeChauffage') return 'publishProperty.progress.features';
  if (field === 'titre' || field === 'description' || field === 'photos') {
    return 'publishProperty.progress.presentation';
  }
  return 'publishProperty.progress.price';
}
export const PUBLICATION_PHONE_PATTERN = /^\+?(?:[\s().-]*\d){7,15}[\s().-]*$/;


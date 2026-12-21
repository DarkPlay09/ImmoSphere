import { ValidatedField } from '../../utils/invalid-fields';

const KEYS = 'publishProperty.featuresStep';

/** Champs validés de l'étape « Caractéristiques », dans l'ordre d'affichage, pour le résumé d'erreurs (I7). */
export const CHARACTERISTICS_VALIDATED_FIELDS: readonly ValidatedField[] = [
  { controlName: 'surfaceHabitable', labelKey: `${KEYS}.surfaces.living`, messageKey: `${KEYS}.errors.positiveSurface` },
  { controlName: 'surfaceTerrain', labelKey: `${KEYS}.surfaces.land`, messageKey: `${KEYS}.errors.negativeSurface` },
  { controlName: 'surfaceTerrasse', labelKey: `${KEYS}.surfaces.terrace`, messageKey: `${KEYS}.errors.negativeSurface` },
  { controlName: 'surfaceJardin', labelKey: `${KEYS}.surfaces.garden`, messageKey: `${KEYS}.errors.negativeSurface` },
  { controlName: 'anneeConstruction', labelKey: `${KEYS}.condition.year`, messageKey: `${KEYS}.errors.year` },
  { controlName: 'typeChauffageId', labelKey: `${KEYS}.condition.heating`, messageKey: `${KEYS}.errors.heatingRequired` },
  { controlName: 'consommationEnergie', labelKey: `${KEYS}.peb.consumption`, messageKey: `${KEYS}.errors.consumption` },
  { controlName: 'numeroPeb', labelKey: `${KEYS}.peb.number`, messageKey: `${KEYS}.errors.pebNumberLength` },
];

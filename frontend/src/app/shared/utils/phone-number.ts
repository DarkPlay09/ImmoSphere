/**
 * Numéro de téléphone facultatif d'un profil, aligné sur la règle de l'API (`UpdateProfileService`) : 8 à 15
 * chiffres, `+` initial permis, espaces, points et tirets acceptés comme séparateurs (l'API les retire).
 */
export const PHONE_NUMBER_PATTERN = /^\+?(?:[\s.-]*\d){8,15}[\s.-]*$/;

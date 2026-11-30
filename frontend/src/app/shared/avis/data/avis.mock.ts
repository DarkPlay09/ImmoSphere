import { Avis } from '../models/avis.model';

/*
 * Identifiants des agences de démonstration de la base locale (seeder), pour que la page d'une agence
 * montre les mêmes chiffres que la liste (`GET /api/agences` calcule déjà la note et le nombre d'avis
 * en base). Provisoire : remplacé par `GET /api/agences/{agenceId}/avis` en phase 3.
 */
export const MOCK_AGENCE_ID_HORIZON_IMMO_LIEGE = 24;
export const MOCK_AGENCE_ID_CAPITAL_HABITAT = 27;
export const MOCK_AGENCE_ID_UCCLE_PATRIMOINE = 33;

/**
 * Avis factices par identifiant d'agence, tant que l'API des avis n'existe pas.
 * Notes identiques à celles de la base locale ; une agence absente de cette table n'a aucun avis.
 */
export const MOCK_AVIS_BY_AGENCE: Readonly<Record<number, readonly Avis[]>> = {
  // 5 avis : (5 + 5 + 4 + 5 + 4) / 5 = 4,6
  [MOCK_AGENCE_ID_HORIZON_IMMO_LIEGE]: [
    {
      id: 5,
      authorName: 'Marie D.',
      rating: 5,
      comment:
        'Très bon accompagnement durant la vente de notre appartement Quai de la Meuse. L’équipe était disponible, rigoureuse sur le dossier notarial et les informations étaient limpides.',
      publishedAt: '2026-09-18T09:30:00Z',
    },
    {
      id: 4,
      authorName: 'Alexandre R.',
      rating: 4,
      comment: 'Bonne communication et visites ciblées organisées rapidement pour notre recherche d’appartement à Liège.',
      publishedAt: '2026-08-22T14:10:00Z',
    },
    {
      id: 3,
      authorName: 'Jean-Marc V.',
      rating: 5,
      comment: 'Estimation juste et vente conclue en moins de trois semaines. Professionnalisme exemplaire.',
      publishedAt: '2026-07-14T10:00:00Z',
    },
    {
      id: 2,
      authorName: 'Sophie L.',
      rating: 5,
      comment: 'Agent à l’écoute, conseils clairs sur le PEB et la fiscalité. Je recommande sans hésiter.',
      publishedAt: '2026-06-20T16:45:00Z',
    },
    {
      id: 1,
      authorName: 'Pieter V.',
      rating: 4,
      comment: 'Service efficace et bilingue, très appréciable pour notre déménagement depuis Hasselt.',
      publishedAt: '2026-06-03T08:15:00Z',
    },
  ],
  // 4 avis : (4 + 4 + 5 + 3) / 4 = 4,0
  [MOCK_AGENCE_ID_CAPITAL_HABITAT]: [
    {
      id: 9,
      authorName: 'Nadia B.',
      rating: 3,
      comment: 'Bon suivi dans l’ensemble, mais quelques délais de réponse pendant les congés.',
      publishedAt: '2026-10-12T12:00:00Z',
    },
    {
      id: 8,
      authorName: 'Thomas G.',
      rating: 5,
      comment: 'Mise en location rapide de notre maison, locataire sérieux trouvé en dix jours.',
      publishedAt: '2026-09-28T09:00:00Z',
    },
    {
      id: 7,
      authorName: 'Claire M.',
      rating: 4,
      comment: 'Équipe réactive et transparente du début à la fin de la vente.',
      publishedAt: '2026-08-02T15:20:00Z',
    },
    {
      id: 6,
      authorName: 'Emma W.',
      rating: 4,
      comment: 'Clear advice and a smooth sale, even though we were living abroad.',
      publishedAt: '2026-05-08T13:00:00Z',
    },
  ],
  // 3 avis : (5 + 4 + 5) / 3 = 4,67, arrondie à 4,7
  [MOCK_AGENCE_ID_UCCLE_PATRIMOINE]: [
    {
      id: 12,
      authorName: 'Karim E.',
      rating: 5,
      comment: 'Excellent accompagnement pour un premier achat à Uccle, rien n’a été laissé au hasard.',
      publishedAt: '2026-10-25T10:40:00Z',
    },
    {
      id: 11,
      authorName: 'Lukas S.',
      rating: 4,
      comment: 'Sehr gute Beratung beim Kauf unserer Wohnung, alles verlief reibungslos.',
      publishedAt: '2026-09-15T11:30:00Z',
    },
    {
      id: 10,
      authorName: 'Julie P.',
      rating: 5,
      comment: 'Agence de proximité, accueil chaleureux et dossier bien préparé.',
      publishedAt: '2026-07-05T09:00:00Z',
    },
  ],
};

/** Jeu de test sur plusieurs pages de 10 : 12 avis, moyenne 4,25 arrondie à 4,3. Rattaché à aucune agence. */
export const MOCK_AVIS_SEVERAL_PAGES: readonly Avis[] = Array.from({ length: 12 }, (_, index) => ({
  id: 100 + index,
  authorName: `Auteur ${index + 1}`,
  // 6 × 5, 4 × 4, 1 × 3 et 1 × 2 : 51 / 12 = 4,25
  rating: [5, 5, 5, 5, 5, 5, 4, 4, 4, 4, 3, 2][index]!,
  comment: `Avis de test n° ${index + 1}.`,
  publishedAt: `2026-0${1 + Math.floor(index / 2)}-1${index % 2}T09:00:00Z`,
}));

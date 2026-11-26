import { Avis } from '../models/avis.model';

/** Agence de `agences.mock.ts` avec plusieurs pages d'avis (12 avis, moyenne 4,25 arrondie à 4,3). */
export const MOCK_AGENCE_ID_WITH_REVIEWS = 1;

/** Agence de `agences.mock.ts` avec un seul avis. */
export const MOCK_AGENCE_ID_ONE_REVIEW = 2;

/**
 * Avis factices par identifiant d'agence, tant que `GET /api/agences/{agenceId}/avis` n'existe pas.
 * Une agence absente de cette table n'a aucun avis.
 */
export const MOCK_AVIS_BY_AGENCE: Readonly<Record<number, readonly Avis[]>> = {
  [MOCK_AGENCE_ID_WITH_REVIEWS]: [
    {
      id: 112,
      authorName: 'Marie D.',
      rating: 5,
      comment:
        'Très bon accompagnement durant la vente de notre appartement Quai de la Meuse. L’équipe était disponible, rigoureuse sur le dossier notarial et les informations étaient limpides.',
      publishedAt: '2026-09-18T09:30:00Z',
    },
    {
      id: 111,
      authorName: 'Alexandre R.',
      rating: 4,
      comment: 'Bonne communication et visites ciblées organisées rapidement pour notre recherche d’appartement à Liège.',
      publishedAt: '2026-08-22T14:10:00Z',
    },
    {
      id: 110,
      authorName: 'Jean-Marc V.',
      rating: 5,
      comment: 'Estimation juste et vente conclue en moins de trois semaines. Professionnalisme exemplaire.',
      publishedAt: '2026-07-14T10:00:00Z',
    },
    {
      id: 109,
      authorName: 'Sophie L.',
      rating: 5,
      comment: 'Agent à l’écoute, conseils clairs sur le PEB et la fiscalité. Je recommande sans hésiter.',
      publishedAt: '2026-06-20T16:45:00Z',
    },
    {
      id: 108,
      authorName: 'Pieter V.',
      rating: 4,
      comment: 'Service efficace et bilingue, très appréciable pour notre déménagement depuis Hasselt.',
      publishedAt: '2026-06-03T08:15:00Z',
    },
    {
      id: 107,
      authorName: 'Nadia B.',
      rating: 3,
      comment: 'Bon suivi dans l’ensemble, mais quelques délais de réponse pendant les congés.',
      publishedAt: '2026-05-12T12:00:00Z',
    },
    {
      id: 106,
      authorName: 'Thomas G.',
      rating: 5,
      comment: 'Mise en location rapide de notre maison, locataire sérieux trouvé en dix jours.',
      publishedAt: '2026-04-28T09:00:00Z',
    },
    {
      id: 105,
      authorName: 'Claire M.',
      rating: 5,
      comment: 'Équipe réactive et transparente du début à la fin de la vente.',
      publishedAt: '2026-04-02T15:20:00Z',
    },
    {
      id: 104,
      authorName: 'Lukas S.',
      rating: 4,
      comment: 'Sehr gute Beratung beim Kauf unserer Wohnung, alles verlief reibungslos.',
      publishedAt: '2026-03-15T11:30:00Z',
    },
    {
      id: 103,
      authorName: 'Isabelle F.',
      rating: 2,
      comment: 'Visites annulées deux fois au dernier moment, l’agence s’est ensuite excusée.',
      publishedAt: '2026-02-19T17:05:00Z',
    },
    {
      id: 102,
      authorName: 'Karim E.',
      rating: 5,
      comment: 'Excellent accompagnement pour un premier achat, rien n’a été laissé au hasard.',
      publishedAt: '2026-01-25T10:40:00Z',
    },
    {
      id: 101,
      authorName: 'Emma W.',
      rating: 4,
      comment: 'Clear advice and a smooth sale, even though we were living abroad.',
      publishedAt: '2026-01-08T13:00:00Z',
    },
  ],
  [MOCK_AGENCE_ID_ONE_REVIEW]: [
    {
      id: 201,
      authorName: 'Julie P.',
      rating: 4,
      comment: 'Agence de proximité, accueil chaleureux et dossier bien préparé.',
      publishedAt: '2026-10-05T09:00:00Z',
    },
  ],
};

export type PhotoEditAction =
  'amenager' | 'supprimer' | 'remplacer' | 'recolorer' | 'renover' | 'ameliorer';

export type PhotoEditRoom = 'salon' | 'cuisine' | 'chambre' | 'salle-de-bain' | 'bureau';

export type PhotoEditStyle =
  'moderne' | 'scandinave' | 'industriel' | 'minimaliste' | 'classique' | 'contemporain';

export type PhotoEditRequest =
  | { mode: 'avance'; prompt: string }
  | ({ mode: 'guide'; instructionsSupplementaires?: string } & (
      | { action: 'amenager' | 'renover'; typePiece: PhotoEditRoom; style: PhotoEditStyle }
      | { action: 'supprimer'; cible: string }
      | { action: 'remplacer'; cible: string; remplacement: string }
      | { action: 'recolorer'; cible: string; couleur: string }
      | { action: 'ameliorer' }
    ));

export interface PhotoEditStatus {
  localPreview?: Blob;
  id: string;
  statut: 'EnAttente' | 'EnCours' | 'Terminee' | 'Echouee' | 'Acceptee';
  apercuExpireLeUtc: string | null;
  apercuUrl: string | null;
  photoAccepteeId: number | null;
}

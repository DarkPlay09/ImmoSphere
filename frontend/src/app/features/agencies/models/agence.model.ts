/**
 * Modèle d'une agence immobilière (UC37).
 *
 * Base du futur contrat d'API (KAN-242). Les champs viennent de deux sources :
 * - `AgenceEntity` côté backend (nom, description, logo, adresse, téléphone, mail, site, BCE) ;
 * - la maquette Figma (cadres « Agences » 183:1169 et « Détails d'une agence » 183:1751).
 *
 * Les champs marqués « absent de AgenceEntity » n'existent pas encore en base :
 * ils restent optionnels et ne doivent pas entraîner de modification de la base
 * sans l'accord de l'équipe.
 */
export interface Agence {
  /** AgenceEntity.Id */
  id: number;
  /** AgenceEntity.Nom */
  name: string;
  /** AgenceEntity.Description : texte court affiché sur la carte et dans l'en-tête. */
  description: string;
  /** AgenceEntity.Logo. Vide : un placeholder est affiché. */
  logoUrl?: string;

  // Adresse (AgenceEntity.Localite, Rue, Numero, CodePostal)
  city: string;
  street?: string;
  number?: string;
  postalCode: string;
  /** Absent de AgenceEntity : quartier ou zone affiché après la ville (« Quai de la Meuse & Centre »). */
  district?: string;
  /**
   * Absent de AgenceEntity : déduite du code postal par l'API, qui l'omet si le code
   * postal n'est pas belge. Sert au filtre par région de la liste, jamais affichée.
   */
  region?: AgenceRegion;

  // Contact
  /** AgenceEntity.NumeroTel */
  phone?: string;
  /** AgenceEntity.Mail */
  email?: string;
  /** AgenceEntity.LienPlateforme */
  website?: string;

  // Agréments
  /** AgenceEntity.Bce */
  bce?: string;
  /** AgenceEntity.AnneeFondation : facultative, omise par l'API si elle n'est pas renseignée. */
  foundedYear?: number;
  /** Forme juridique (SRL, SA, etc.). */
  legalForm?: string;
  /** Numéro d'agrément IPI (« Agréée IPI N° 508.914 »). */
  ipiNumber?: string;
  /** Absent de AgenceEntity : badge « Membre Federia ». */
  federiaMember?: boolean;

  /** Absent de AgenceEntity : horaires structurés (bloc coordonnées du profil). */
  openingHours?: AgenceOpeningHours[];
  /** Horaires déclarés dans l'espace de gestion (texte libre). */
  openingHoursText?: string;

  /** Absent de AgenceEntity : tags de la carte et de l'en-tête (« Vente », « Location »…). */
  tags: string[];

  /** Absent de AgenceEntity : section « À propos » du profil, un élément par paragraphe. */
  about?: string[];
  /** Absent de AgenceEntity : encarts « Conformité légale », « Expertise PEB »… de la section « À propos ». */
  highlights?: AgenceHighlight[];

  /**
   * Section « Spécifications de l'agence ».
   * En base, AgenceSpecificationEntity relie l'agence à une liste générique de
   * SpecificationEntity (Titre, Description, Emoticon) : la correspondance avec
   * ces 4 catégories reste à définir dans le contrat d'API.
   */
  specifications: AgenceSpecifications;

  // Avis (UC9) : calculés en base par `GET /api/agences` à partir des avis reçus par les agents
  // de l'agence (même source que la page de l'agence). Absents sans avis : la carte affiche « aucune note ».
  /** Note moyenne sur 5, arrondie à une décimale. */
  rating?: number;
  /** Nombre d'avis clients vérifiés. */
  reviewCount?: number;
  // Hors périmètre UC37 (biens : autre UC). Affiché seulement s'il est fourni.
  /** Absent de AgenceEntity : nombre de biens disponibles. */
  propertyCount?: number;
  /** Six derniers biens vendus récemment par l'agence (sans prix ni adresse exacte). */
  recentSoldProperties?: AgenceSoldProperty[];
  /** Six derniers biens publiés à vendre ou à louer par l'agence. */
  availableProperties?: AgenceAvailableProperty[];
  /** Membres actifs de l'agence visibles publiquement (nom, photo et téléphone professionnel uniquement). */
  team?: AgenceTeamMember[];
}

/** Aperçu public d'un bien vendu par une agence : photo, titre, type et commune uniquement. */
export interface AgenceSoldProperty {
  id: number;
  title: string;
  imageUrl?: string;
  propertyType: string;
  city: string;
}

/** Aperçu public d'un bien actuellement proposé (à vendre ou à louer) par une agence. */
export interface AgenceAvailableProperty {
  id: number;
  title: string;
  imageUrl?: string;
  price?: number;
  propertyType: string;
  transactionType: 'sale' | 'rent';
  city: string;
  postalCode?: string;
}

/** Membre actif d'une agence affiché sur la page publique (sans e-mail ni profil public). */
export interface AgenceTeamMember {
  id: number;
  firstName: string;
  lastName: string;
  photoUrl?: string;
  phone?: string;
  isManager?: boolean;
}

/** Clés alignées sur `footer.regions` des traductions. */
export type AgenceRegion = 'brussels' | 'flanders' | 'wallonia';

export interface AgenceSpecifications {
  /** « Zone d'activité prioritaire » */
  zone: string;
  /** « Typologies de biens gérées » */
  propertyTypes: string;
  /** « Pôles de transaction » */
  transactionPoles: string;
  /** « Langues véhiculées » */
  languages: AgenceLanguage[];
}

export interface AgenceLanguage {
  /** Libellé traduit via `agences.detail.languages.<code>`. */
  code: 'fr' | 'nl' | 'de' | 'en' | 'es' | 'it';
  /** Affiche la mention « maternelle ». */
  native?: boolean;
}

export interface AgenceOpeningHours {
  /** Libellé traduit des jours concernés. */
  days: AgenceOpeningDays;
  /** Format « HH:mm ». */
  opens: string;
  closes: string;
  /** Affiche la mention « sur rendez-vous ». */
  byAppointment?: boolean;
}

export type AgenceOpeningDays = 'mondayToFriday' | 'saturday' | 'sunday';

export interface AgenceHighlight {
  /** Nom d'une icône Material Symbols. */
  icon: string;
  title: string;
  text: string;
}

import type { Property360View } from '../../../shared/properties/models/property-360-view.model';
import type { CommercialStatus } from '../../../shared/properties/models/commercial-status.model';
import type { PropertyPosition } from '../../../shared/properties/models/property-position.model';
import type { BelgiumRegion } from '../../../shared/notaries/models/property-map-tiem.model';

export interface BienDetailResponseDto {
  id: number;
  titre: string;
  description: string;
  prix: number;

  codePostal: number;
  localite: string;
  province: string;
  region?: BelgiumRegion | null;

  adresseConfidentielle: boolean;
  rue: string | null;
  numero: number | null;
  boite: string | null;
  position?: PropertyPosition | null;
  positionApproximative?: PropertyPosition | null;

  emailContact: string | null;
  telephoneContact: string | null;
  /** Absent des anciennes réponses : la carte « Agent du bien » le traite comme inconnu. */
  vendeur?: VendeurBienResponseDto | null;

  typeBien: string;
  typeTransaction: string;

  etatCommercial?: CommercialStatus | null;
  autoriseVisites?: boolean;

  peb: string;
  documentPeb?: string | null;

  images: readonly ImageBienResponseDto[];
  vues360: readonly Vue360ResponseDto[];
  documentsAdditionnels?: readonly DocumentAdditionnelBienResponseDto[];
  couvertureInternet?: readonly CouvertureInternetBienResponseDto[];
  caracteristiques: CaracteristiquesBienResponseDto;
  equipements: EquipementsBienResponseDto;

  nombreFavoris: number;
  informationsAnnexes: readonly string[];
}

export interface CouvertureInternetBienResponseDto {
  operateur: string;
  typeReseau: string | null;
  technologie: string | null;
  descendantMinMbps: number | null;
  descendantMaxMbps: number | null;
  montantMinMbps: number | null;
  montantMaxMbps: number | null;
  verifieLeUtc: string;
}

export type Vue360ResponseDto = Property360View;

export interface ImageBienResponseDto {
  url: string;
  ordre: number;
  texteAlternatif: string;
  estRetoucheeParIa?: boolean;
}

export interface DocumentAdditionnelBienResponseDto {
  id: number;
  nom: string;
  chemin: string;
  typeMime: string;
  tailleOctets: number;
  ordre: number;
}

export interface CaracteristiquesBienResponseDto {
  anneeConstruction: number;
  surfaceHabitable: number;
  surfaceTerrain: number;
  surfaceJardin: number;
  surfaceTerrasse: number;

  etage: number;
  nombreEtages: number;
  nombreChambres: number;
  nombreSallesDeBain: number;
  nombreToilettes: number;

  consommationEnergie: number | null;
  numeroPeb: string;

  etat: string;
  etatVente: string;
  typeConfiguration: string;
  typeChauffage: string;
}

/** Vendeur du bien : nom abrégé (« Noah L. »), photo et agence (`null` pour un particulier). */
export interface VendeurBienResponseDto {
  nom: string;
  photoProfil: string | null;
  agenceId: number | null;
  nomAgence: string | null;
}

export interface EquipementsBienResponseDto {
  garage: boolean;
  parking: boolean;
  jardin: boolean;
  balcon: boolean;
  cave: boolean;
  terrasse: boolean;
  grenier: boolean;
  ascenseur: boolean;
  piscine: boolean;
  cheminee: boolean;
}

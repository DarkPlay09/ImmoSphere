import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';

import { environment } from '../../../../../environments/environments';

import { parsePebRating } from '../../../shared/properties/models/peb-rating.model';
import { resolveApiImageUrl } from '../../../shared/properties/mappers/property-search.mapper';

import { BienAccueilResponseDto, HomeProperty } from './home-property.model';

@Injectable({
  providedIn: 'root',
})
export class HomePropertiesApiService {
  private readonly http = inject(HttpClient);

  private readonly apiUrl = `${environment.apiUrl}/api/accueil/biens`;

  getProperties(): Observable<HomeProperty[]> {
    return this.http.get<BienAccueilResponseDto[]>(this.apiUrl).pipe(
      map((biens) =>
        biens.flatMap((bien) => {
          const property = this.toProperty(bien);

          return property ? [property] : [];
        }),
      ),
    );
  }

  /**
   * Convertit le DTO .NET vers le modèle Property
   * déjà utilisé par les cartes Angular.
   */
  private toProperty(bien: BienAccueilResponseDto): HomeProperty | null {
    const transaction = bien.typeTransaction.trim().toLowerCase();

    // Ne pas transformer un type inconnu en "vente"
    // silencieusement.
    if (transaction !== 'vente' && transaction !== 'location') {
      return null;
    }

    return {
      id: bien.id,
      title: bien.titre,
      price: bien.prix,

      city: bien.localite,
      postalCode: bien.codePostal,
      region: bien.region,

      // L'endpoint de liste ne communique
      // volontairement aucune adresse précise.
      addressVisibility: 'city-only',

      imageUrl: resolveApiImageUrl(bien.imagePrincipale) ?? '/logo/logo-immosphere.png',

      transactionType: transaction === 'vente' ? 'sale' : 'rent',

      commercialStatus: bien.etatCommercial ?? null,
      allowsVisits: bien.autoriseVisites === true,

      isVisit360: bien.visite360,
      isNew: false,

      peb: parsePebRating(bien.peb),

      bedrooms: bien.nombreChambres,
      bathrooms: bien.nombreSallesDeBain,
      areaM2: bien.surfaceHabitable,
    };
  }

}

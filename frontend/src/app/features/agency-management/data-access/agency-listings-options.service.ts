import { Injectable, inject } from '@angular/core';
import { Observable, catchError, forkJoin, map, of } from 'rxjs';

import { PropertySearchOptionsService } from '../../../shared/properties/data-access/property-search-options.service';
import { PropertySearchOption } from '../../../shared/properties/models/property-search-options.model';
import { AgencyListingsOption } from '../models/agency-listings.model';
import { memberFullName } from '../pages/agency-team/agency-team-view';
import { AgencyTeamService } from './agency-team.service';

/** Choix des listes déroulantes de la page des annonces. */
export interface AgencyListingsOptions {
  agents: AgencyListingsOption[];
  activeAgents: AgencyListingsOption[];
  transactionTypes: AgencyListingsOption[];
  propertyTypes: AgencyListingsOption[];
}

const NO_OPTIONS: AgencyListingsOptions = { agents: [], activeAgents: [], transactionTypes: [], propertyTypes: [] };

/**
 * Agents de l'équipe (même API que la page Équipe) et référentiels publics des types de transaction et de bien.
 * Un échec laisse les listes vides : seul « Tous » reste proposé, la liste des annonces fonctionne toujours.
 */
@Injectable({ providedIn: 'root' })
export class AgencyListingsOptionsService {
  private readonly team = inject(AgencyTeamService);
  private readonly references = inject(PropertySearchOptionsService);

  getOptions(includeAgents = true): Observable<AgencyListingsOptions> {
    const members$ = includeAgents
      ? this.team.getTeam({ query: '', role: null }).pipe(catchError(() => of([])))
      : of([]);

    return forkJoin({
      members: members$,
      references: this.references.getOptions(),
    }).pipe(
      map(({ members, references }) => ({
        agents: members.map((member) => ({ id: member.id, label: memberFullName(member) })),
        activeAgents: members
          .filter((member) => member.status === 'ACTIF')
          .map((member) => ({ id: member.id, label: memberFullName(member) })),
        transactionTypes: references.typesTransactions.map(toOption),
        propertyTypes: references.typesBiens.map(toOption),
      })),
      catchError(() => of(NO_OPTIONS)),
    );
  }
}

function toOption(option: PropertySearchOption): AgencyListingsOption {
  return { id: option.id, label: option.libelle };
}

import { NgClass } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

import { PebRating, parsePebRating } from '../../models/peb-rating.model';

type PebBadgeSize = 'small' | 'medium' | 'large' | 'certificate';

const RATING_CLASS: Readonly<Record<PebRating, string>> = {
  'A++': 'peb-badge--a-double-plus',
  'A+': 'peb-badge--a-plus',
  A: 'peb-badge--a',
  'A-': 'peb-badge--a-minus',
  'B+': 'peb-badge--b-plus',
  B: 'peb-badge--b',
  'B-': 'peb-badge--b-minus',
  'C+': 'peb-badge--c-plus',
  C: 'peb-badge--c',
  'C-': 'peb-badge--c-minus',
  'D+': 'peb-badge--d-plus',
  D: 'peb-badge--d',
  'D-': 'peb-badge--d-minus',
  'E+': 'peb-badge--e-plus',
  E: 'peb-badge--e',
  'E-': 'peb-badge--e-minus',
  F: 'peb-badge--f',
  G: 'peb-badge--g',
};

@Component({
  selector: 'app-peb-badge',
  imports: [NgClass],
  templateUrl: './peb-badge.component.html',
  styleUrl: './peb-badge.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PebBadgeComponent {
  readonly rating = input.required<string>();
  readonly size = input<PebBadgeSize>('medium');
  readonly prefix = input<'PEB' | 'EPC'>('PEB');

  readonly normalizedRating = computed(() =>
    parsePebRating(this.rating()) ?? this.rating().trim().toUpperCase(),
  );

  readonly classes = computed(() => {
    const rating = parsePebRating(this.rating());

    return [
      `peb-badge--${this.size()}`,
      rating ? RATING_CLASS[rating] : 'peb-badge--unknown',
    ];
  });
}

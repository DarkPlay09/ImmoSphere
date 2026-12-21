import { Router } from '@angular/router';
import { concat, concatMap, ignoreElements, MonoTypeOperatorFunction, of, tap, timer } from 'rxjs';

export const DRAFT_SAVED_DISPLAY_MS = 1200;

export function returnAfterDraftSave<T>(router: Router, enabled: boolean): MonoTypeOperatorFunction<T> {
  return enabled
    ? concatMap((result) => concat(
        of(result),
        timer(DRAFT_SAVED_DISPLAY_MS).pipe(
          tap(() => void router.navigate(['/account/properties'])),
          ignoreElements(),
        ),
      ))
    : (source) => source;
}

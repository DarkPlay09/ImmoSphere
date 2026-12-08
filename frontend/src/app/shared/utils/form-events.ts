import { ChangeDetectorRef, Signal, effect, inject } from '@angular/core';
import { AbstractControl } from '@angular/forms';

/**
 * Pour un composant OnPush qui reçoit un formulaire du parent : le réaffiche à chaque événement du formulaire
 * (valeur, statut, « touché »), y compris quand le parent le modifie (`markAllAsTouched`, `reset`).
 * À appeler dans le constructeur.
 */
export function refreshOnFormEvents(form: Signal<AbstractControl>): void {
  const changeDetector = inject(ChangeDetectorRef);
  effect((onCleanup) => {
    const subscription = form().events.subscribe(() => changeDetector.markForCheck());
    onCleanup(() => subscription.unsubscribe());
  });
}

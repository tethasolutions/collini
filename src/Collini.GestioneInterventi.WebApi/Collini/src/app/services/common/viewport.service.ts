import { Injectable } from '@angular/core';

/** Unica soglia "telefono" dell'app: la stessa va usata nei fogli di stile. */
@Injectable({ providedIn: 'root' })
export class ViewportService {

    private readonly _phone = window.matchMedia('(max-width: 767.98px)');

    get isPhone(): boolean {
        return this._phone.matches;
    }
}

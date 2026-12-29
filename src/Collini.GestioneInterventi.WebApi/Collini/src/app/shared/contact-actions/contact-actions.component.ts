import { Component, Input, OnChanges } from '@angular/core';
import { extractPhoneNumbers, PhoneNumber } from './phone-numbers';

/** Telefono e indirizzo del cliente con i pulsanti "Chiama" e "Mappe". */
@Component({
    selector: 'app-contact-actions',
    templateUrl: './contact-actions.component.html',
    styleUrls: ['./contact-actions.component.scss'],
    standalone: false
})
export class ContactActionsComponent implements OnChanges {

    @Input() telephone: string;
    @Input() address: string;

    numbers: PhoneNumber[] = [];
    mapsUrl: string;

    ngOnChanges() {
        this.numbers = extractPhoneNumbers(this.telephone);
        const address = (this.address || '').trim();
        this.mapsUrl = address ? `https://www.google.com/maps/search/?api=1&query=${encodeURIComponent(address)}` : null;
    }
}

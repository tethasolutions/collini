import { Component, OnInit, ViewChild } from '@angular/core';
import { Router } from '@angular/router';
import { filter, switchMap, tap } from 'rxjs/operators';
import { BaseComponent } from '../shared/base.component';
import { JobCountersModel } from '../shared/models/job-counters.model';
import { JobDetailModel } from '../shared/models/job-detail.model';
import { JobModalComponent } from '../job-modal/job-modal.component';
import { JobsService } from '../services/jobs.service';
import { MessageBoxService } from '../services/common/message-box.service';

interface HomeTile {
    title: string;
    url: string;
    /** contatore da mostrare; assente per le voci senza numeri */
    counter?: keyof JobCountersModel;
    /** "scadute" o "scaduti", secondo la voce */
    expired?: string;
}

@Component({
    selector: 'collini-home',
    templateUrl: 'home.component.html',
    styleUrls: ['./home.component.scss'],
    standalone: false
})
export class HomeComponent extends BaseComponent implements OnInit {

    @ViewChild('jobModal', { static: true }) jobModal: JobModalComponent;

    readonly tiles: HomeTile[] = [
        { title: 'Richieste', url: '/jobs/acceptance', counter: 'acceptance', expired: 'scadute' },
        { title: 'In Lavorazione', url: '/jobs/active', counter: 'actives', expired: 'scadute' },
        { title: 'Banco', url: '/jobs/desk', counter: 'desks', expired: 'scadute' },
        { title: 'Preventivi', url: '/jobs/quotations', counter: 'preventives', expired: 'scaduti' },
        { title: 'Ordini fornitori', url: '/jobs/orders', counter: 'supplierOrders', expired: 'scaduti' },
        { title: 'Calendario', url: '/jobs/activities', counter: 'interventions', expired: 'scaduti' },
        { title: 'Conti da fare', url: '/jobs/completed', counter: 'completed', expired: 'scadute' },
        { title: 'Conti pronti', url: '/jobs/billing', counter: 'billing', expired: 'scadute' },
        { title: 'Pagati', url: '/jobs/paid' },
        { title: 'Sospesi', url: '/jobs/suspended', counter: 'suspended' }
    ];

    jobCounters = new JobCountersModel();
    customer = '';

    constructor(
        private readonly _router: Router,
        private readonly _jobsService: JobsService,
        private readonly _messageBox: MessageBoxService
    ) {
        super();
    }

    ngOnInit() {
        this.getJobCounters();
    }

    getJobCounters() {
        this._subscriptions.push(
            this._jobsService.getJobCounters()
                .pipe(tap(e => this.jobCounters = e))
                .subscribe()
        );
    }

    searchCustomer() {
        // il testo passa nello stato della navigazione: l'URL resta /search
        this._router.navigate(['/search'], { state: { cliente: this.customer.trim() } });
    }

    createJob() {
        const request = new JobDetailModel();

        this._subscriptions.push(
            this.jobModal.open(request)
                .pipe(
                    filter(e => e),
                    switchMap(() => this._jobsService.createJob(request)),
                    tap(() => this._messageBox.success(`Richiesta creata`)),
                    tap(() => this.getJobCounters())
                )
                .subscribe()
        );
    }
}

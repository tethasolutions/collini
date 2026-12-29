import { Component, ElementRef, OnInit, ViewChild } from '@angular/core';
import { GridDataResult } from '@progress/kendo-angular-grid';
import { JobsService } from '../services/jobs.service';
import { AddressesService } from '../services/addresses.service';
import { MessageBoxService } from '../services/common/message-box.service';
import { BaseComponent } from '../shared/base.component';
import { State } from '@progress/kendo-data-query';
import { filter, map, switchMap, tap } from 'rxjs/operators';
import { CustomerModalComponent } from '../customer-modal/customer-modal.component';
import { CustomerModel } from '../shared/models/customer.model';
import { AddressModel } from '../shared/models/address.model';
import { AddressModalComponent } from '../address-modal/address-modal.component';
import { Router, NavigationEnd } from '@angular/router';
import { JobStatusEnum } from '../shared/enums/job-status.enum';
import { JobCountersModel } from "../shared/models/job-counters.model";
import { JobBusService } from '../services/job-bus.service';

@Component({
    selector: 'app-jobs',
    templateUrl: './jobs.component.html',
    styleUrls: ['./jobs.component.scss'],
    standalone: false
})

export class JobsComponent extends BaseComponent implements OnInit {

  @ViewChild('tabs', { static: true }) tabs: ElementRef<HTMLElement>;

  jobCounters = new JobCountersModel();

  constructor(private router: Router, private readonly _jobsService: JobsService, private readonly _bus:JobBusService) {
      super();      
  }

  protected getJobCounters() {
    this._subscriptions.push(
      this._jobsService.getJobCounters()
        .pipe(
            tap(e => {
              console.log(e);
              this.jobCounters = e;
              // i contatori allargano le schede: riporto in vista quella attiva
              this.showActiveTab();
            })
        )
        .subscribe()
    );
  }

  /** Scorre la riga delle schede (non la pagina) fino a quella aperta. */
  private showActiveTab() {
    setTimeout(() => {
      const row = this.tabs.nativeElement;
      const active = row.querySelector<HTMLElement>('.nav-link.active');
      if (active) {
        const offset = active.getBoundingClientRect().left - row.getBoundingClientRect().left;
        row.scrollLeft += offset - (row.clientWidth - active.offsetWidth) / 2;
      }
    });
  }

  ngOnInit() {
    this._subscriptions.push(
      this.router.events
        .pipe(
          filter(e => e instanceof NavigationEnd),
          tap(() => this.showActiveTab())
        )
        .subscribe()
    );
    if (this.router.routerState.snapshot.url === '/jobs') {
      this.router.navigate(['/jobs/acceptance']);
    }
    this.getJobCounters();
    this._subscriptions.push(
      this._bus.onJobUpdated
      .pipe(
        tap(()=>this.getJobCounters())
      )
      .subscribe()
    );

    

  }
}

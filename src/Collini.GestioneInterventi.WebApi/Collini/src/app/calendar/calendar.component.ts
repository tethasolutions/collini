import { Component, OnInit, ViewChild } from '@angular/core';
import { DateChangeEvent, EventClickEvent, SchedulerEvent } from '@progress/kendo-angular-scheduler';
import { addDays } from '@progress/kendo-date-math';
import { EMPTY, Subject } from 'rxjs';
import { ActivityModel } from '../shared/models/activity.model';
import { BaseComponent } from '../shared/base.component';
import { ActivityModalComponent } from '../activity-modal/activity-modal.component';
import { catchError, filter, map, switchMap, tap } from 'rxjs/operators';
import { MessageBoxService } from '../services/common/message-box.service';
import { ActivitiesService } from '../services/activities.service';
import { ViewportService } from '../services/common/viewport.service';
import { CalendarModel } from '../shared/models/calendar.model';
import { ActivityStatusEnum } from '../shared/enums/activity-status.enum';

@Component({
    selector: 'app-calendar',
    templateUrl: './calendar.component.html',
    styleUrls: ['./calendar.component.scss'],
    standalone: false
})
export class CalendarComponent extends BaseComponent implements OnInit {

    @ViewChild('activityModal', { static: true }) activityModal: ActivityModalComponent;

    calendar = new CalendarModel();
    toolbarWidth: number;
    // vista iniziale: 0 = Giorno, 1 = Settimana
    readonly initialView: number;

    readonly status = ActivityStatusEnum;

    // periodo visibile nello scheduler, con un margine di qualche giorno
    private _range: { from: Date, to: Date } = null;
    private readonly _loadRange$ = new Subject<{ from: Date, to: Date }>();

    // public selectedDate: Date = displayDate;
    public selectedDate: Date = new Date();
    // public events: SchedulerEvent[] = sampleDataWithResources;

    /* public resources: any[] = [
      {
        data: [
          { text: "Meeting Room 101", value: 1, color: "#ffc000" },
          { text: "Meeting Room 201", value: 2, color: "#92d050" },
          { text: "Meeting Room 301", value: 3, color: "#00b0f0" }
        ],
        field: "roomId",
        valueField: "value",
        textField: "text",
        colorField: "color",
      }
    ]; */

    constructor(
        private readonly _messageBox: MessageBoxService,
        private readonly _activitiesService: ActivitiesService,
        viewport: ViewportService
    ) {
        super();
        this.initialView = viewport.isPhone ? 0 : 1;
    }

    test(event: any) {
        console.log(event);
    }

    modificaIntervento(event: EventClickEvent) {
        const pointerEvent = event.originalEvent as PointerEvent;

        // controllo che sia il pulsante sinistro del mouse
        if (pointerEvent.button !== 0) {
            return;
        }

        this._subscriptions.push(
            this._activitiesService.getActivity(event.event.id)
                .pipe(
                    switchMap(e => this.activityModal.open(e)),
                    tap(x => !x && this._getCalendar()),
                    filter(e => e),
                    map(() => this.activityModal.options),
                    switchMap(e => this._activitiesService.updateActivity(e, e.id)),
                    map(() => this.activityModal.options),
                    tap(e => this._messageBox.success(`Intervento aggiornato`)),
                    tap(() => this._getCalendar())
                )
                .subscribe()
        );
    }

    aggiungiNuovoIntervento() {
        const request = new ActivityModel();
        this._subscriptions.push(
            this.activityModal.open(request)
                .pipe(
                    filter(e => e),
                    switchMap(() => this._activitiesService.createActivity(request)),
                    tap(e => {
                        this._messageBox.success(`Intervento creato`);
                    }),
                    tap(() => {
                        this._getCalendar();
                    })
                )
                .subscribe()
        );
    }

    public onSchedulerResize(width: number) {
        this.toolbarWidth = width;
    }

    onDateChange(event: DateChangeEvent) {
        const from = addDays(event.dateRange.start, -7);
        const to = addDays(event.dateRange.end, 8);

        // lo scheduler può ripetere l'evento senza che il periodo sia cambiato
        if (this._range?.from.getTime() === from.getTime() && this._range?.to.getTime() === to.getTime()) {
            return;
        }

        this._range = { from, to };
        this._getCalendar();
    }

    protected _getCalendar() {
        if (this._range) {
            this._loadRange$.next(this._range);
        }
    }

    ngOnInit() {
        // switchMap scarta le risposte di periodi non più visibili
        this._subscriptions.push(
            this._loadRange$
                .pipe(
                    switchMap(range => this._activitiesService.getCalendar(range.from, range.to)
                        .pipe(catchError(() => EMPTY))),
                    tap(e => this.calendar = e)
                )
                .subscribe()
        );
    }
}


const currentYear = new Date().getFullYear();
const parseAdjust = (eventDate: string): Date => {
    const date = new Date(eventDate);
    date.setFullYear(currentYear);
    return date;
};

const randomInt = (min: any, max: any): number => {
    return Math.floor(Math.random() * (max - min + 1)) + min;
}

export const displayDate = new Date(currentYear, 5, 24);


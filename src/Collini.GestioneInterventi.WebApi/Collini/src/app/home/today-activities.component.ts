import { Component, EventEmitter, OnInit, Output, ViewChild } from '@angular/core';
import { SchedulerEvent } from '@progress/kendo-angular-scheduler';
import { addDays, getDate } from '@progress/kendo-date-math';
import { filter, map, switchMap, tap } from 'rxjs/operators';
import { BaseComponent } from '../shared/base.component';
import { ActivityModalComponent } from '../activity-modal/activity-modal.component';
import { ActivitiesService } from '../services/activities.service';
import { MessageBoxService } from '../services/common/message-box.service';
import { UserService } from '../services/security/user.service';
import { ActivityStatusEnum } from '../shared/enums/activity-status.enum';

/** Evento del calendario con i dati aggiunti da ActivitiesService.getCalendar. */
type TodayActivity = SchedulerEvent & {
    operatorId: number;
    status: ActivityStatusEnum;
    cliente: string;
    commessa: string;
    telefono: string;
    indirizzo: string;
};

/** Interventi di oggi ancora da fare, assegnati a chi è collegato. Se non ce ne sono non mostra nulla. */
@Component({
    selector: 'app-today-activities',
    templateUrl: './today-activities.component.html',
    styleUrls: ['./today-activities.component.scss'],
    standalone: false
})
export class TodayActivitiesComponent extends BaseComponent implements OnInit {

    @ViewChild('activityModal', { static: true }) activityModal: ActivityModalComponent;

    /** un intervento è stato modificato dalla finestra */
    @Output() readonly changed = new EventEmitter<void>();

    activities: TodayActivity[] = [];

    constructor(
        private readonly _activitiesService: ActivitiesService,
        private readonly _userService: UserService,
        private readonly _messageBox: MessageBoxService
    ) {
        super();
    }

    ngOnInit() {
        this._load();
    }

    /** Il nome arriva seguito da telefono e indirizzo per gli interventi pianificati: qui sono a parte. */
    customerName(activity: TodayActivity): string {
        let name: string = (activity.cliente || '').split(' - Tel: ')[0].trim();
        const suffix = ` - ${activity.indirizzo}`;
        if (activity.indirizzo && name.endsWith(suffix)) {
            name = name.slice(0, -suffix.length);
        }
        return name;
    }

    open(activity: TodayActivity) {
        this._subscriptions.push(
            this._activitiesService.getActivity(activity.id)
                .pipe(
                    switchMap(e => this.activityModal.open(e)),
                    // chiusa senza salvare: può essere stata eliminata o segnata pagata
                    tap(saved => !saved && this._refresh()),
                    filter(e => e),
                    map(() => this.activityModal.options),
                    switchMap(e => this._activitiesService.updateActivity(e, e.id)),
                    tap(() => this._messageBox.success(`Intervento aggiornato`)),
                    tap(() => this._refresh())
                )
                .subscribe()
        );
    }

    private _refresh() {
        this._load();
        this.changed.emit();
    }

    private _load() {
        const today = getDate(new Date());
        const tomorrow = addDays(today, 1);
        const userId = this._userService.getUser()?.id;
        const toDo = [ActivityStatusEnum.Planned, ActivityStatusEnum.MaterialReady];

        this._subscriptions.push(
            this._activitiesService.getCalendar(today, tomorrow)
                .pipe(
                    tap(calendar => this.activities = (calendar.activities as TodayActivity[])
                        .filter(a => a.operatorId === userId && toDo.includes(a.status))
                        .sort((a, b) => a.start.getTime() - b.start.getTime()))
                )
                .subscribe()
        );
    }
}

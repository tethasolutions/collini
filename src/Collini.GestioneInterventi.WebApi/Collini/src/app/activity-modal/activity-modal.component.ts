import { Component, Input, ViewChild } from '@angular/core';
import { ActivityModel } from '../shared/models/activity.model';
import { ModalComponent } from '../shared/modal.component';
import { NgForm } from '@angular/forms';
import { Role } from '../services/security/models';
import { MessageBoxService } from '../services/common/message-box.service';
import { listEnum, markAsDirty } from '../services/common/functions';
import { JobOperatorModel } from '../shared/models/job-operator.model';
import { JobsService } from '../services/jobs.service';
import { catchError, debounce, filter, map, switchMap, tap } from 'rxjs/operators';
import { ActivityStatusEnum } from '../shared/enums/activity-status.enum';
import { SimpleLookupModel } from '../shared/models/simple-lookup.model';
import { JobModel } from '../shared/models/job.model';
import { ActivitiesService } from '../services/activities.service';
import { NoteModel } from '../shared/models/note.model';
import { NotesModalComponent } from '../notes-modal/notes-modal.component';
import { Observable, Subject, of, timer } from 'rxjs';
import { CopyActivityModalComponent } from '../copy-activity-modal/copy-activity-modal.component';
import { JobModalComponent } from '../job-modal/job-modal.component';
import { NoteModalComponent } from '../note-modal/note-modal.component';
import { NotesService } from '../services/notes.service';
import { QuotationDetailModel } from '../shared/models/quotation-detail.model';
import { QuotationsService } from '../services/quotations.service';
import { QuotationModalComponent } from '../quotation-modal/quotation-modal.component';
import { Router } from '@angular/router';
import { SecurityService } from '../services/security/security.service';
import { UserService } from '../services/security/user.service';
import { JobDetailModel } from '../shared/models/job-detail.model';
import { CreateJobFromActivityModel } from '../shared/models/create-job-from-activity.model';

@Component({
    selector: 'app-activity-modal',
    templateUrl: './activity-modal.component.html',
    styleUrls: ['./activity-modal.component.scss'],
    standalone: false
})
export class ActivityModalComponent extends ModalComponent<ActivityModel> {

  @Input() enableDetailRequest: boolean = true;

  @ViewChild('form') form: NgForm;
  @ViewChild('notesModal', { static: true }) notesModal: NotesModalComponent;
  @ViewChild('copyActivityModal', { static: true }) copyActivityModal: CopyActivityModalComponent;
  @ViewChild('jobModal', { static: false }) jobModal: JobModalComponent;
  @ViewChild('noteModal', { static: true }) noteModal: NoteModalComponent;
  readonly role = Role;

  operators: Array<JobOperatorModel> = [];
  private _selectedJobs: Array<JobModel> = [];
  private readonly _jobFilter$ = new Subject<string>();
  jobsFiltered: Array<JobModel> = [];
  states = listEnum<ActivityStatusEnum>(ActivityStatusEnum);
  activityNotes: Array<NoteModel> = [];
  /** solo su telefono: azioni secondarie aperte sopra la barra dei pulsanti */
  mostraAltro = false;

  constructor(
    private readonly _messageBox: MessageBoxService,
    private readonly _jobsService: JobsService,
    private readonly _notesService: NotesService,
    private readonly _quotationsService: QuotationsService,
    private readonly _activityService: ActivitiesService,
    private readonly _router: Router,
    private readonly _securityService: SecurityService,
    private readonly _userService: UserService
  ) {
    super();
    this._initJobSearch();
  }

  // metodo senza valore di ritorno: un gestore che restituisce false annulla il click,
  // e con esso l'invio del modulo da SALVA
  chiudiAltro(): void {
    this.mostraAltro = false;
  }

  override open(options: ActivityModel): Observable<boolean> {
    const result = super.open(options);
    this.mostraAltro = false;
    this.loadData()
    return result;
  }


  protected _canClose() {
    markAsDirty(this.form);

    if (this.form.invalid) {
      this._messageBox.error('Compilare correttamente tutti i campi');
    }

    return this.form.valid;
  }

  protected _readOperators() {
    this._subscriptions.push(
      this._jobsService.getOperators()
        .pipe(
          tap(e => {
            this.operators = e;
          })
        )
        .subscribe()
    );
  }

  // ricerca sul server, da 3 caratteri; sotto la soglia resta la sola richiesta selezionata
  private _initJobSearch() {
    this._subscriptions.push(
      this._jobFilter$
        .pipe(
          debounce(value => timer(this._isSearchable(value) ? 300 : 0)),
          switchMap(value => this._isSearchable(value)
            ? this._jobsService.lookupJobs(value, null).pipe(catchError(() => of([])))
            : of(this._selectedJobs)),
          tap(e => this.jobsFiltered = e)
        )
        .subscribe()
    );
  }

  private _isSearchable(value: string): boolean {
    return value != null && value.length >= 3;
  }

  protected _readSelectedJob() {
    this._selectedJobs = [];
    this.jobsFiltered = [];
    this._jobFilter$.next(null);

    if (this.options == null || this.options.jobId == null) {
      return;
    }

    this._subscriptions.push(
      this._jobsService.lookupJobs(null, this.options.jobId)
        .pipe(
          tap(e => {
            this._selectedJobs = e;
            this.jobsFiltered = e;
          })
        )
        .subscribe()
    );
  }

  payJob() {
    this._messageBox.confirm(`Salvare e impostare a pagato l'intervento?`, 'Conferma l\'azione').subscribe(result => {
      if (result == true) {
        this._subscriptions.push(
          this._activityService.payJob(this.options.id)
            .pipe(
              tap(e => this._messageBox.success(`Intervento aggiornato con successo`)),
              tap(() => this.dismiss())
            )
            .subscribe()
        );
      }
    });
  }

  saveAndNewQuotation(activity: ActivityModel) {
    this._messageBox.confirm(`Salvare e creare un preventivo?`, 'Conferma l\'azione').subscribe(result => {
      if (result == true) {
        this._subscriptions.push(
          this._activityService.saveAndQuotation(activity, activity.id)
            .pipe(
              tap(e => this._messageBox.success(`Intervento aggiornato con successo`)),
              tap(() => this.dismiss())
            )
            .subscribe()
        );
      }
    });
  }

  copyActivity() {
    this.copyActivityModal.open(this.options)
      .pipe(
        filter(x => x),
        tap(() => this.dismiss())
      )
      .subscribe()
  }

  deleteActivity() {
    this._messageBox.confirm(`Sei sicuro di voler cancellare l'intervento?`, 'Conferma l\'azione').subscribe(result => {
      if (result == true) {
        this._subscriptions.push(
          this._activityService.deleteActivity(this.options.id)
            .pipe(
              tap(e => this._messageBox.success(`Intervento cancellato con successo`)),
              tap(() => this.dismiss())
            )
            .subscribe()
        );
      }
    });
  }

  viewNotes() {
    this.notesModal.id = this.options.id;
    this.notesModal.loadData();
    this.notesModal.open(null);
    /* this._subscriptions.push(
      this._notesService.getActivityNotes(this.options.id)
        .pipe(
            map(e => {
              this.activityNotes = e;
            }),
            switchMap(e => this.notesModal.open(e))
        )
      .subscribe()
    ); */


    /* this._subscriptions.push(
      this.notesModal.open(null)
          .pipe(
              filter(e => e),
              tap(e => {
                  this.customer.addresses.push(request);
                  if (request.isMainAddress) {
                      this.customer.mainAddress = request;
                      this.customer.addresses.forEach((item: AddressModel) => {
                          item.isMainAddress = item.tempId === request.tempId;
                      });
                  }
                  this._messageBox.success(`Indirizzo creato con successo`);
              })
          )
          .subscribe()
    ); */
  }

  viewLastNote() {
    this.notesModal.id = this.options.jobId;
    this._subscriptions.push(
      this._notesService.getLastJobNote(this.options.jobId)
        .pipe(
          switchMap(e => this.noteModal.open(e)),
          filter(e => e),
          map(() => this.noteModal.options),
          switchMap(e => this._notesService.updateNote(e, e.id)),
          map(() => this.noteModal.options),
          tap(e => this._messageBox.success(`Nota aggiornata`)),
        )
        .subscribe()
    );
  }

  /** Pulsante "Nuova segnalazione": operatore assegnatario dell'intervento oppure amministratore. */
  get canCreateReport(): boolean {
    if (this.options == null || this.options.id == null || this.options.jobId == null) {
      return false;
    }
    const user = this._userService.getUser();
    return this._securityService.isAuthorized(Role.Administrator) ||
      (user != null && this.options.operatorId === user.id);
  }

  createReport() {
    const activityId = this.options.id;
    const originJobCode = this.options.jobCode;
    const user = this._userService.getUser();

    this._subscriptions.push(
      this._jobsService.getJobDetail(this.options.jobId)
        .pipe(
          map(origin => {
            // Cliente, indirizzo, fonte e categoria copiati dalla richiesta di origine
            const request = new JobDetailModel();
            request.customerId = origin.customerId;
            request.customer = origin.customer ?? request.customer;
            request.customerAddressId = origin.customerAddressId;
            request.sourceId = origin.sourceId;
            request.productTypeId = origin.productTypeId;
            request.operatorId = user != null ? user.id : null;
            return request;
          }),
          switchMap(request => this.jobModal.openFromActivity(request, originJobCode)),
          filter(e => e),
          map(() => {
            const o = this.jobModal.options;
            const dto = new CreateJobFromActivityModel();
            dto.sourceActivityId = activityId;
            dto.description = o.description;
            dto.operatorId = o.operatorId;
            dto.jobDate = o.jobDate;
            dto.expirationDate = o.expirationDate;
            dto.sourceId = o.sourceId;
            dto.productTypeId = o.productTypeId;
            dto.attachments = this.jobModal.attachmentsUploads.map(a => ({
              fileName: a.fileName,
              displayName: a.originalFileName
            }));
            return dto;
          }),
          switchMap(dto => this._jobsService.createJobFromActivity(dto)),
          tap(() => this._messageBox.success(`Nuova segnalazione creata`))
        )
        .subscribe()
    );
  }

  handleFilter(value: string) {
    this._jobFilter$.next(value);
  }


  public loadData() {
    this._readSelectedJob();

    this._readOperators();

  }

  editJob() {

    this._subscriptions.push(
      this._jobsService.getJobDetail(this.options.jobId)
        .pipe(
          map(e => {
            return e;
          }),
          switchMap(e => this.jobModal.open(e)),
          filter(e => e),
          map(() => this.jobModal.options),
          switchMap(e => this._jobsService.updateJob(e, e.id)),
          map(() => this.jobModal.options),
          tap(e => this._messageBox.success(`Job '${e.description}' aggiornato`)),
          tap(e => {
            this.options.jobDescription = e.description;
          })
        )
        .subscribe()
    );
  }
}

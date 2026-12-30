import { Component, ViewChild } from '@angular/core';
import { NgForm } from '@angular/forms';
import { listEnum, markAsDirty } from '../services/common/functions';
import { MessageBoxService } from '../services/common/message-box.service';
import { Role, UpdateUserRequest } from '../services/security/models';
import { ModalComponent } from '../shared/modal.component';
import { passwordRules } from './password-policy';

@Component({
    selector: 'collini-user-modal',
    templateUrl: 'user-modal.component.html',
    standalone: false
})
export class UserModalComponent extends ModalComponent<UpdateUserRequest> {

    @ViewChild('form')
    form: NgForm;

    readonly role = Role;
    /** utente nuovo: la password è obbligatoria */
    isNew = false;
    readonly roles = listEnum<Role>(Role);//.filter(e=> e!= Role.Administrator);


    constructor(
        private readonly _messageBox: MessageBoxService
    ) {
        super();
       
    }

    protected _canClose() {
        markAsDirty(this.form);

        if (this.form.invalid) {
            this._messageBox.error('Compilare correttamente tutti i campi');
        }

        if (this.form.invalid) {
            return false;
        }

        // controllato qui: la finestra si chiude prima della risposta del server e si perderebbe quanto scritto
        const password = this.options.password;

        if ((this.isNew || password) && !passwordRules(password, this.options.userName).every(e => e.ok)) {
            this._messageBox.error('La password deve avere almeno 8 caratteri, con maiuscola, minuscola e numero, ed essere diversa dal nome utente');
            return false;
        }

        return true;
    }

}

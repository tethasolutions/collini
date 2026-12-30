import { Component, OnInit } from '@angular/core';
import { NgForm } from '@angular/forms';
import { Router } from '@angular/router';
import { finalize, tap } from 'rxjs/operators';
import { BaseComponent } from '../shared/base.component';
import { MessageBoxService } from '../services/common/message-box.service';
import { SecurityService } from '../services/security/security.service';
import { UserService } from '../services/security/user.service';
import { ChangePasswordModel, UpdateProfileModel, User } from '../services/security/models';
import { PASSWORD_MAX_LENGTH, passwordRules } from './password-policy';

@Component({
    selector: 'collini-profile',
    templateUrl: 'profile.component.html',
    styleUrls: ['./profile.component.scss'],
    standalone: false
})
export class ProfileComponent extends BaseComponent implements OnInit {

    readonly maxLength = PASSWORD_MAX_LENGTH;

    user: User;
    profile: UpdateProfileModel;
    password = new ChangePasswordModel();
    showPassword = false;
    busy = false;

    constructor(
        private readonly _security: SecurityService,
        private readonly _userService: UserService,
        private readonly _messageBox: MessageBoxService,
        private readonly _router: Router
    ) {
        super();
    }

    get rules() {
        return passwordRules(this.password.newPassword, this.user.userName);
    }

    get mismatch() {
        return !!this.password.confirmNewPassword && this.password.confirmNewPassword !== this.password.newPassword;
    }

    get canChangePassword() {
        return !this.busy && !!this.password.currentPassword && this.rules.every(e => e.ok) &&
            this.password.confirmNewPassword === this.password.newPassword;
    }

    ngOnInit() {
        this.user = this._userService.getUser();
        this.profile = UpdateProfileModel.fromUser(this.user);
    }

    saveProfile(form: NgForm) {
        if (form.invalid) {
            this._messageBox.error('Compilare correttamente tutti i campi');
            return;
        }

        this._subscriptions.push(
            this._security.updateProfile(this.profile)
                .pipe(
                    tap(e => this.user = e),
                    tap(() => this._messageBox.success('Dati aggiornati'))
                )
                .subscribe()
        );
    }

    changePassword(form: NgForm) {
        if (!this.canChangePassword) {
            return;
        }

        const forced = this.user.mustChangePassword;

        this.busy = true;
        this._subscriptions.push(
            this._security.changePassword(this.password)
                .pipe(
                    tap(e => {
                        this.user = e;
                        this.password = new ChangePasswordModel();
                        this.showPassword = false;
                        form.resetForm();
                        this._messageBox.success('Password cambiata');

                        if (forced) {
                            this._router.navigateByUrl('/home');
                        }
                    }),
                    // anche dopo un errore: il messaggio lo mostra response.interceptor
                    finalize(() => this.busy = false)
                )
                .subscribe()
        );
    }

}

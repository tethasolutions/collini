import { Component } from '@angular/core';
import { BaseComponent } from '../shared/base.component';
import { Credentials } from '../services/security/models';
import { SecurityService } from '../services/security/security.service';
import { UserService } from '../services/security/user.service';
import { Router } from '@angular/router';
import { finalize, tap } from 'rxjs';

@Component({
    selector: 'collini-login',
    templateUrl: 'login.component.html',
    styleUrls: ['./login.component.scss'],
    standalone: false
})
export class LoginComponent extends BaseComponent {

    readonly credentials = new Credentials();
    showPassword = false;
    busy = false;

    constructor(
        private readonly _security: SecurityService,
        private readonly _router: Router,
        readonly userService: UserService
    ) {
        super();
    }

    login() {
        if (this.busy) {
            return;
        }

        this.busy = true;
        this._subscriptions.push(
            this._security.login(this.credentials)
                .pipe(
                    tap(() => this._router.navigateByUrl('/home')),
                    // anche dopo un errore: il messaggio lo mostra response.interceptor
                    finalize(() => this.busy = false)
                )
                .subscribe()
        );
    }
}

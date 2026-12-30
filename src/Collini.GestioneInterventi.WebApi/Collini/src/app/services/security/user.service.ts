import { Injectable } from '@angular/core';
import { User } from './models';
import { StorageService } from '../common/storage.service';
import { Subject } from 'rxjs';

@Injectable()
export class UserService {

    private readonly _userChanged = new Subject<User>();
    private readonly _userKey = 'currentUser';
    private _currentUser: User = null;

    readonly userChanged = this._userChanged.asObservable();
    /** l'ultima uscita è dovuta al server che non accetta più il codice di accesso */
    sessionExpired = false;

    constructor(
        private readonly _storage: StorageService
    ) {
    }

    getUser() {
        if (this._currentUser) {
            return this._currentUser;
        }

        const json = this._storage.get<User>(this._userKey, false);

        if (json) {
            this._currentUser = User.build(json);
        }

        return this._currentUser;
    }

    setUser(user: User) {
        this._removeUser();
        this.sessionExpired = false;

        user = User.build(user);

        this._storage.save(user, this._userKey, false);
        this._currentUser = user;
        this._saveAttachmentsCookie(user.accessToken);

        this._userChanged.next(this._currentUser);

        return this._currentUser;
    }

    removeUser() {
        this._removeUser();

        this._userChanged.next(null);
    }

    /** il server ha rifiutato una richiesta perché la password va cambiata */
    requirePasswordChange() {
        const user = this.getUser();

        if (user && !user.mustChangePassword) {
            this.setUser({ ...user, mustChangePassword: true } as User);
        }
    }

    hasUser() {
        return !!this._storage.get(this._userKey, false);
    }

    private _removeUser() {
        this._storage.delete(this._userKey, false);
        this._currentUser = null;
        this._saveAttachmentsCookie(null);
    }

    // i link agli allegati si aprono senza intestazioni: il server riconosce l'utente da questo cookie
    private _saveAttachmentsCookie(token: string) {
        const secure = location.protocol === 'https:' ? '; Secure' : '';
        const value = token ? encodeURIComponent(token) : '; Max-Age=0';

        document.cookie = `collini_token=${value}; Path=/; SameSite=Strict${secure}`;
    }
}

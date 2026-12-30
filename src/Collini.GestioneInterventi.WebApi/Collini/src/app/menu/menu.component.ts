import { Component, HostListener, OnInit } from '@angular/core';
import { BaseComponent } from '../shared/base.component';
import { Router, NavigationEnd } from '@angular/router';
import { filter, tap, take } from 'rxjs/operators';
import { SecurityService } from '../services/security/security.service';
import { UserService } from '../services/security/user.service';
import { Role, User } from '../services/security/models';
import { fromEvent } from 'rxjs';

@Component({
    selector: 'collini-menu',
    templateUrl: 'menu.component.html',
    styleUrls: ['./menu.component.scss'],
    standalone: false
})
export class MenuComponent extends BaseComponent implements OnInit {

    readonly dropDownMenuEntry = DropDownMenuEntry;
    readonly menu: Menu = new Menu(
        [
            new MenuEntry(['/jobs'], 'Gestione Richieste',
                e => e.startsWith('/jobs'),
                e => e.isAuthenticated()
            ),
            new MenuEntry(['/calendar'], 'Calendario',
                e => e.startsWith('/calendar'),
                e => e.isAuthenticated()
            ),
            new MenuEntry(['/search'], 'Ricerca',
                e => e.startsWith('/search'),
                e => e.isAuthenticated()
            ),
            new DropDownMenuEntry('Anagrafiche', [
                new MenuEntry(['/users'], 'Utenti',
                    e => e.startsWith('/users'),
                    e => e.isAuthorized(Role.Administrator)
                ),
                new MenuEntry(['/customers'], 'Clienti',
                    e => e.startsWith('/customers'),
                    e => e.isAuthenticated()
                ),
                new MenuEntry(['/providers'], 'Fornitori',
                    e => e.startsWith('/providers'),
                    e => e.isAuthenticated()
                )
            ]),
            new MenuEntry(['/login'], 'Login',
                e => e.startsWith('/login'),
                e => !e.isAuthenticated()
            )
        ]
    );

    user: User;
    isMoreOpen = false;
    isUserMenuOpen = false;
    isLoginPage = false;

    constructor(
        private readonly _router: Router,
        private readonly _security: SecurityService,
        private readonly _user: UserService
    ) {
        super();
    }

    ngOnInit() {
        this.user = this._user.getUser();
        this._subscribeRouterEvents();
        this._subscribeSecurityEvents();
    }

    get mustChangePassword() {
        return !!this.user?.mustChangePassword;
    }

    /** Iniziali di nome e cognome; se mancano, le prime due lettere del nome utente. */
    get initials() {
        const fromName = [this.user.name, this.user.surname]
            .map(e => (e || '').trim().charAt(0))
            .join('');

        return (fromName || this.user.userName.slice(0, 2)).toUpperCase();
    }

    /** Voci sempre visibili nella barra in basso su telefono. */
    get barEntries(): MenuEntry[] {
        if (this.mustChangePassword) {
            return [];
        }

        return this.menu.entries.filter(e => e.enabled && BAR_ROUTES.includes(e.urlCommands[0]));
    }

    /** Tutto il resto, comprese le voci dei menu a tendina: finisce in "Altro". */
    get moreEntries(): MenuEntry[] {
        if (this.mustChangePassword) {
            return [];
        }

        return this.menu.entries
            .filter(e => e.enabled && !BAR_ROUTES.includes(e.urlCommands[0]))
            .reduce((all, e) => all.concat(e instanceof DropDownMenuEntry ? e.entries.filter(s => s.enabled) : [e]), [] as MenuEntry[]);
    }

    icon(entry: MenuEntry) {
        return ICONS[entry.urlCommands[0]];
    }

    shortName(entry: MenuEntry) {
        return entry.urlCommands[0] === '/jobs' ? 'Richieste' : entry.name;
    }

    @HostListener('document:keydown.escape')
    closeMore() {
        this.isMoreOpen = false;
        this.isUserMenuOpen = false;
    }

    @HostListener('document:click')
    closeUserMenu() {
        this.isUserMenuOpen = false;
    }

    toggleUserMenu(event: Event) {
        // senza, il click arriverebbe al documento e richiuderebbe subito il menu
        event.stopPropagation();
        this.isUserMenuOpen = !this.isUserMenuOpen;
    }

    toggle(dropDown: DropDownMenuEntry) {
        if (dropDown.isOpen) {
            dropDown.close();
            return;
        }

        dropDown.open();

        setTimeout(() =>
            this._subscriptions.push(
                fromEvent(document, 'click')
                    .pipe(
                        take(1),
                        tap(() => dropDown.close())
                    )
                    .subscribe()
            )
        );
    }

    private _subscribeRouterEvents() {
        this._subscriptions.push(
            this._router.events
                .pipe(
                    filter(e => e instanceof NavigationEnd),
                    tap(e => this.isLoginPage = (e as NavigationEnd).urlAfterRedirects.startsWith('/login')),
                    tap(e => this.menu.refresh((e as NavigationEnd).url, this._security)),
                    tap(() => this.closeMore())
                )
                .subscribe()
        );
    }

    private _subscribeSecurityEvents() {
        this._subscriptions.push(
            this._user.userChanged
                .pipe(
                    tap(e => this.user = e),
                    tap(() => this.menu.refresh(this._router.url, this._security))
                )
                .subscribe()
        );
    }

}

const BAR_ROUTES = ['/jobs', '/calendar', '/search', '/login'];

const ICONS: { [route: string]: string } = {
    '/jobs': 'fa-clipboard-list',
    '/calendar': 'fa-calendar-days',
    '/search': 'fa-magnifying-glass',
    '/login': 'fa-right-to-bracket',
    '/users': 'fa-user-gear',
    '/customers': 'fa-users',
    '/providers': 'fa-truck'
};

export class Menu {

    constructor(
        readonly entries: (MenuEntry | DropDownMenuEntry)[]
    ) {
    }

    refresh(url: string, security: SecurityService) {
        this.entries
            .forEach(e => e.refresh(url, security));
    }

}

export class MenuEntry {

    active: boolean;
    enabled: boolean;

    constructor(
        readonly urlCommands: any[],
        readonly name: string,
        protected readonly _isActive: (url: string) => boolean,
        protected readonly _isEnabled: (security: SecurityService) => boolean,
        readonly divider?: boolean
    ) {

    }

    refresh(url: string, security: SecurityService) {
        this.enabled = this._isEnabled(security);
        this.active = this._isActive(url);
    }
}

export class DropDownMenuEntry extends MenuEntry {

    readonly isDropDown = true;

    override active: boolean;
    override enabled: boolean;
    isOpen = false;

    constructor(
        name: string,
        readonly entries: MenuEntry[]
    ) {
        super([], name, () => entries.some(e => e.active), () => entries.some(e => e.enabled))
    }

    override refresh(url: string, security: SecurityService) {
        this.entries
            .forEach(e => e.refresh(url, security));

        super.refresh(url, security);
    }

    open() {
        this.isOpen = true;
    }

    close() {
        this.isOpen = false;
    }
}

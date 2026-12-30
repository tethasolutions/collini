# Aggiornamento framework: fase 0 (stato di partenza)

Riferimento: .NET 7 + Angular 16, branch `upgrade_framework`.

La fotografia contiene dati dei clienti, quindi sta **fuori dal repository**, in `..\Collini-baseline` (accanto alla cartella del progetto):

| Cartella | Contenuto |
|---|---|
| `app-net7`, `spa` | copia pubblicata dell'applicazione attuale, per confrontare vecchio e nuovo sugli stessi dati |
| `json-net7` | 528 risposte GET |
| `shots-net7` | schermate delle maschere |
| `host` | avvio in sola lettura di una versione pubblicata |
| `scripts` | `snapshot.js`, `compare.js`, `shots.js` |

Attenzione: due GET scrivono sul database (`activities/payjob/{id}`, `notes/last-job-note/{id}`). L'host le blocca.

## Confronto dopo un aggiornamento
```
cd ..\Collini-baseline\host
dotnet build -c Release -p:Tfm=net7.0 -p:AppDir=<percorso completo di app-net7>
# avviare host.exe <spa> <cartella WebApi> <porta>, una volta per il vecchio e una per il nuovo
node ..\scripts\snapshot.js http://localhost:5201 ..\json-vecchio
node ..\scripts\snapshot.js http://localhost:5202 ..\json-nuovo
node ..\scripts\compare.js ..\json-vecchio ..\json-nuovo
```
Vecchio e nuovo vanno fotografati nello stesso momento: contatori e scadenze dipendono dall'ora.

## Difetti già presenti (non causati dall'aggiornamento)
- [x] Filtro per data nelle griglie: errore 500 risolto (`ModelBinders/DataSourceDateFilter.cs`, 168 prove con `scripts/datefilters.js`).
- [x] Filtro "Stato": risolto con `shared/multiselect-grid-column-filter.component.ts` (mancava anche nei preventivi). Prova: `scripts/gridfilters-ui.js`.
- [ ] Ricerca: ordinamento o filtro su campi che il modello non ha danno 500 (provati `description` e `activityStart`; da verificare se la maschera li offre).

## Non coperto dalla fotografia
- Allegati: la cartella `wwwroot\attachments` non esiste in locale, quindi i download danno errore. Da provare dove ci sono i file.
- Utente con ruolo operatore (le prove usano un amministratore).
- Login e logout reali.
- Menu "Note" e tutte le scritture: vedi sotto.

## Salvataggi da provare a mano (copia del DB, invio email disattivato)
- [ ] Login, logout, cambio password
- [ ] Utente: nuovo, modifica
- [ ] Cliente e fornitore: nuovo, modifica, elimina
- [ ] Indirizzo: nuovo, modifica, elimina, imposta principale
- [ ] Richiesta: nuova, modifica, elimina
- [ ] Preventivo: nuovo, modifica, allegato (carica, scarica, rimuovi)
- [ ] Ordine fornitore: nuovo, modifica
- [ ] Intervento: nuovo, modifica, elimina, duplica
- [ ] Intervento: "SALVA e PREV", "SALVA e PAGATO", "Nuova segnalazione"
- [ ] Note: nuova, modifica, allegati
- [ ] Email all'operatore
- [ ] Esportazioni PDF/Excel, se usate
- [ ] Accesso come operatore: calendario e maschera intervento

## Fase 1: backend .NET 10
- Aggiornati i 5 progetti a `net10.0`; EF Core, Microsoft.Extensions e NewtonsoftJson 10.0.16; Telerik.UI.for.AspNet.Core 2026.4.1214. AutoMapper resta 12.0.1.
- `FolderProfile.pubxml` (ignorato da git): percorso e framework `net10.0`.
- Confronto con .NET 7 sulle 528 GET: tutte identiche. Nessuna migrazione EF richiesta.
- Il feed privato Telerik risponde 401. I pacchetti sono anche su nuget.org: `dotnet restore "src/Collini - GestioneInterventi.sln" --source https://api.nuget.org/v3/index.json`.
- Da fare: salvataggi a mano (elenco sopra), prova su IIS con Hosting Bundle .NET 10.

## Fase 2: frontend (un salto di versione alla volta)

### 16 → 17 (fatto)
- Angular 17.3.12, TypeScript 5.4.5, zone.js 0.14.10, Kendo 15.5.0, tema Bootstrap 7.2.1; builder invariato.
- Aggiunte 31 traduzioni italiane Kendo in `messages.it.xlf`.
- Kendo va aggiornato disinstallando e reinstallando tutti i pacchetti insieme, altrimenti npm segnala ERESOLVE.
- Build produzione e sviluppo ok; 38 schermate su 40 identiche ad Angular 16 (`scripts/pixeldiff.js`); filtri provati (`scripts/gridfilters-ui.js`); 0 errori console.
- Da provare a mano: salvataggi, allegati, editor, trascinamento nel calendario, `npm start`.

### 17 → 18 (fatto)
- Angular 18.2.14, Kendo 18.5.2, tema Bootstrap 10.6.0, drawing 1.21.0; TypeScript e zone.js invariati; builder invariato.
- `app.module.ts`: `HttpClientModule` → `provideHttpClient(withInterceptorsFromDi())`.
- Aggiunte 33 traduzioni. Due (`kendo.timeline`) servono solo alla build di sviluppo: verificare sempre anche quella.
- `ng update` va eseguito con `NG_DISABLE_VERSION_CHECK=1`, altrimenti scarica la CLI 22 che richiede Node 24.15.
- Differenze visive: larghezze colonne griglie, grigio sui giorni del mese precedente in calendario, grigi del tema. Filtri ok, 0 errori console.
- Obiettivo finale: Angular 21.

### 18 → 19 (fatto)
- Angular 19.2, TypeScript 5.8.3, zone.js 0.15.1, Kendo 19.3.0, tema Bootstrap 11.3.2.
- Migrazione: `standalone: false` in 37 file (in 19 il default è cambiato).
- Aggiunte 67 traduzioni.
- `styles.scss`: ripristinata la misura degli interruttori (il tema 11 la dimezza).
- Differenze visive residue: menu a tendina disabilitati/filtri con sfondo bianco e bordo invece che grigio pieno.

### 19 → 20 (fatto)
- Angular 20.3, Kendo 20.1.2, tema Bootstrap 12.2.3; TypeScript 5.8 e zone.js invariati.
- Migrazione: `moduleResolution: bundler` in `tsconfig.json`, default degli schematics in `angular.json`.
- Aggiunte 16 traduzioni.
- Licenza: rimosso `kendo-ui-license.txt` (scaduto il 18/10/2025, aveva la precedenza). Ora vale `%AppData%\Telerik\telerik-license.txt`; ogni PC che compila deve averlo, poi `npm run kendo-license`. Da non committare.
- Filtri, menu telefono, build produzione e sviluppo ok, 0 errori console; schermate invariate a parte data e ora.

### 20 → 21 (fatto, traguardo raggiunto)
- Angular 21.2, TypeScript 5.9, Kendo 21.4.1, tema Bootstrap 12.3.0, drawing 1.23.1.
- `main.ts`: `provideZoneChangeDetection()` (dalla migrazione, necessario). `tsconfig.json`: tolto `lib`.
- La migrazione converte anche i template a `@if`/`@for`: annullata (fuori ambito; `*ngIf` funziona ancora, è deprecato).
- Aggiunte 6 traduzioni. Build, filtri, menu telefono ok; 0 errori console.
- Restano: prove di scrittura (salvataggi, allegati, email, editor, trascinamento in calendario), `npm run release`, IIS con Hosting Bundle .NET 10.

## UI/UX (piano telefono)

### Fase 1: base grafica e login (fatta)
- Colori in `styles/_tokens.scss`, soglia telefono in `ViewportService` (767.98px).
- Login ridisegnato, mostra password, pulsante bloccato durante l'accesso, `autocomplete` per i gestori password; menu nascosto nel login.
- Prova: `scripts/login-ui.js` (risposte simulate).

### Fase 2: menu, schede, Home (fatta)
- Sotto 768px barra in basso (Richieste, Calendario, Ricerca, Altro); sopra, barra in alto con voce attiva sottolineata. Tolto il pulsante a hamburger.
- Schede richieste su una riga scorrevole, quella attiva portata in vista.
- Home a 2 colonne su telefono; Pagati senza contatori; "Calendario".
- Prova: `scripts/navmobile.js`. Richieste su telefono: griglia ancora a 1400px che scorre nel riquadro (fase 4).

### Fase 3: lavoro dell'operatore (fatta)
- Calendario sotto 768px: apre in Giorno; Settimana con giorni larghi 90px che scorrono di lato.
- Finestre a schermo intero su telefono, pulsanti fissi in basso.
- Intervento su telefono: "Chiama" e "Mappe" (`shared/contact-actions`). Backend: `customerTelephone` e `customerAddress` in ActivityViewModel.
- Pubblicare insieme backend e frontend: senza il backend nuovo i pulsanti non compaiono.
- Prova: `scripts/fase3-ui.js`.

### Fase 4: elenchi a schede (fatta)
- Sotto 768px Richieste, Interventi, Preventivi, Ordini e Ricerca sono schede: stessa griglia Kendo, stile in `styles/_cards.scss`.
- Ogni colonna ha una classe `col-*`: una colonna nuova deve averla (`class` e `headerClass`).
- Telefono e indirizzo con "Chiama" e "Mappe" (non in Interventi: stanno nel nome cliente).
- Clienti, Fornitori, Utenti restano griglie che scorrono.
- Prova: `scripts/fase4-ui.js`.

### Pulsanti delle finestre su telefono
- Una riga sola. Intervento: ANNULLA, Nuova segnalazione, "⋯" (Elimina, Duplica, SALVA e PREV, SALVA e PAGATO), SALVA.
- Un pulsante nuovo nella finestra intervento da mettere sotto "⋯" va marcato `azione-altro`.

### Nuova Home (fatta)
- Cerca cliente (apre Ricerca filtrata), Nuova richiesta, "I tuoi interventi di oggi" (solo assegnati e da fare; assente se vuoto), riquadri compatti con contatori a parole.
- Tolti i riquadri "Calendario Interventi" e "Ricerca" (restano nel menu).
- Prova: `scripts/home-ui.js` (interventi simulati).

### Sessione: scade dopo 8 ore di inattività
- **Prima di pubblicare o avviare il nuovo backend** applicare la migrazione `UltimaAttivitaUtente` (`sessione-8-ore.sql` o `dotnet ef database update`), altrimenti il login va in errore.
- Contata per utente su tutti i dispositivi. Al primo avvio tutti rifanno il login.
- Ore modificabili con `Collini:SessionIdleHours` in appsettings (predefinito 8, non serve aggiungerlo).

### Cambio password obbligatorio e profilo
- **Prima del nuovo backend** applicare la migrazione `CambioPasswordObbligatorio` (`cambio-password.sql`, dopo `sessione-8-ore.sql`). Pubblicare backend e frontend insieme.
- La migrazione obbliga tutti, Administrator compreso, a cambiare password e rifare il login.
- Requisiti: 8-64 caratteri, maiuscola, minuscola, numero, diversa dal nome utente. Tenere allineati `PasswordPolicy.cs` e `password-policy.ts`.
- 5 password errate: blocco 15 minuti (colonne `FailedLoginCount`, `LockedUntil`).
- La build di sviluppo del frontend chiama `http://localhost:60093` (`environments/environment.ts`).

### Allegati solo con login
- `/attachments/<file>` e `download-file` richiedono la sessione (cookie `collini_token`, valido solo per gli allegati). I file restano in `wwwroot\attachments`.
- Non aggiungere altri modi di servire `wwwroot` (IIS statico, proxy): aggirerebbero il controllo.

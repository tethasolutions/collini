export interface PhoneNumber {
    /** come scritto nel campo, da mostrare sul pulsante */
    label: string;
    /** sole cifre (ed eventuale +), per il collegamento tel: */
    value: string;
}

/**
 * Il campo telefono è testo libero ("rif. Rossi 333-1234567 / 0331 123456"):
 * restituisce un numero per ogni telefono riconosciuto.
 */
export function extractPhoneNumbers(text: string): PhoneNumber[] {
    const result: PhoneNumber[] = [];
    // tratti di sole cifre e separatori
    const chunks = (text || '').replace(/\S+@\S+/g, ' ').match(/\+?\d(?:[ .\-\/]*\d)*/g) || [];

    for (const chunk of chunks) {
        // alternati: gruppo di cifre, separatore, gruppo di cifre...
        const parts = chunk.split(/([ .\-\/]+)/);
        let label = '';
        let digits = '';
        const close = () => {
            const count = digits.replace('+', '').length;
            if (count >= 6 && !result.some(n => n.value === digits)) {
                result.push({ label: label.trim(), value: digits });
            }
            label = digits = '';
        };

        for (let i = 0; i < parts.length; i += 2) {
            const group = parts[i];
            const separator = i > 0 ? parts[i - 1] : '';
            const count = digits.replace('+', '').length;
            const added = group.replace('+', '').length;
            const max = digits.startsWith('+') ? 13 : 11;

            // nuovo numero: troppo lungo per essere lo stesso, oppure "/" dopo un numero già intero
            if (count + added > max || (count >= 6 && separator.includes('/')) || (count >= 9 && added >= 3)) {
                close();
            }
            label += digits ? separator + group : group;
            digits += group;
        }
        close();
    }
    return result;
}

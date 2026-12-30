/** Stessi requisiti del server (PasswordPolicy.cs): qui servono solo a mostrarli mentre si scrive. */
export const PASSWORD_MAX_LENGTH = 64;

export function passwordRules(password: string, userName: string) {
    const value = password || '';

    return [
        { text: 'Almeno 8 caratteri', ok: value.length >= 8 && value.length <= PASSWORD_MAX_LENGTH },
        { text: 'Una lettera maiuscola', ok: /\p{Lu}/u.test(value) },
        { text: 'Una lettera minuscola', ok: /\p{Ll}/u.test(value) },
        { text: 'Un numero', ok: /\p{Nd}/u.test(value) },
        { text: 'Diversa dal nome utente', ok: !!value && value.toLowerCase() !== (userName || '').toLowerCase() }
    ];
}

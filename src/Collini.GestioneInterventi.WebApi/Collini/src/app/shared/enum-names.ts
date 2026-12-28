import { PipeTransform } from '@angular/core';
import { Dictionary } from '../services/common/models';

/** Testi dei valori di un enum numerico, presi dalla stessa pipe usata per mostrarli nelle griglie. */
export function enumNames(values: object, pipe: PipeTransform): Dictionary<number, string> {
    return Object.values(values)
        .filter((value): value is number => typeof value === 'number')
        .reduce((names, value) => ({ ...names, [value]: pipe.transform(value) }), {});
}

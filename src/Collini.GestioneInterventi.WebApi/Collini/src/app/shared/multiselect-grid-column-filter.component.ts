import { Component, Input, OnInit } from '@angular/core';
import { ColumnComponent, FilterService } from '@progress/kendo-angular-grid';
import { CompositeFilterDescriptor, FilterDescriptor } from '@progress/kendo-data-query';
import { Dictionary } from '../services/common/models';

/** Condizioni semplici contenute in un filtro, anche annidate. */
function flatten(filter: CompositeFilterDescriptor): Array<FilterDescriptor> {
    return (filter?.filters ?? []).reduce<Array<FilterDescriptor>>(
        (all, e) => all.concat('filters' in e ? flatten(e) : [e]), []);
}

/** Menu filtro di una colonna con valori fissi (es. gli stati): una casella per ogni valore. */
@Component({
    selector: 'app-multiselect-grid-column-filter',
    template: `
        <div class="form-check text-nowrap" *ngFor="let option of options">
            <label class="form-check-label">
                <input type="checkbox" class="form-check-input" [checked]="selected.has(option.value)"
                    (change)="toggle(option.value)">
                {{option.text}}
            </label>
        </div>
    `,
    standalone: false
})
export class MultiselectGridColumnFilterComponent implements OnInit {

    @Input() column: ColumnComponent;
    @Input() filter: CompositeFilterDescriptor;
    @Input() filterService: FilterService;
    @Input() data: Dictionary<number, string>;

    options: Array<{ value: number; text: string }> = [];
    readonly selected = new Set<number>();

    ngOnInit() {
        this.options = Object.keys(this.data)
            .map(key => ({ value: Number(key), text: this.data[Number(key)] }));

        flatten(this.filter)
            .filter(e => e.field === this.column.field)
            .forEach(e => this.selected.add(e.value));
    }

    toggle(value: number) {
        if (!this.selected.delete(value)) {
            this.selected.add(value);
        }

        this.filterService.filter({
            logic: 'or',
            filters: Array.from(this.selected)
                .map(e => <FilterDescriptor>{ field: this.column.field, operator: 'eq', value: e })
        });
    }
}

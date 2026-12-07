import { Directive } from '@angular/core';
import { NativeFieldControl } from '../field/native-field-control';

@Directive({ selector: 'select[muSelect]' })
export class Select extends NativeFieldControl {}

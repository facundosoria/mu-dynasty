import { Directive } from '@angular/core';
import { NativeFieldControl } from '../field/native-field-control';

@Directive({ selector: 'input[muInput], textarea[muInput]' })
export class Input extends NativeFieldControl {}

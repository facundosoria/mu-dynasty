import { Directive } from '@angular/core';
import { PRELOAD_ON_CONTACT_ONLY } from '@shared/ui/link';

/**
 * The link fetches its route only when it is reached, as the links of the frame do: it is on
 * the first screen of every phone, and the registration is the heaviest route there is.
 */
@Directive({ selector: 'a[muPreloadOnContact]', providers: [PRELOAD_ON_CONTACT_ONLY] })
export class PreloadOnContact {}

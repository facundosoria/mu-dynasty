import { Component, input } from '@angular/core';
import type { Community } from '@data-access/models';
import { SectionHeader } from '@shared/ui/section-header';
import { CommunityLinks } from '@widgets/community';

/** The invitation to the community that closes the home page. */
@Component({
  selector: 'mu-community-band',
  imports: [CommunityLinks, SectionHeader],
  template: `<section class="mu-container block band mu-reveal" [attr.data-reveal]="'rise'">
    <mu-section-header title="Sumate a la comunidad" i18n-title />
    <mu-community-links [community]="community()" variant="band" />
  </section>`,
  styleUrls: ['../home-block.css', './community-band.css'],
})
export class CommunityBand {
  readonly community = input.required<Community>();
}

import { Component } from '@angular/core';
import { Panel, Skeleton } from '@shared/ui';

/** The shape of the main card and of the requirements while the downloads load. */
@Component({
  selector: 'mu-downloads-skeleton',
  imports: [Panel, Skeleton],
  templateUrl: './downloads-skeleton.html',
  styleUrl: './downloads-skeleton.css',
  host: { class: 'mu-stack' },
})
export class DownloadsSkeleton {}

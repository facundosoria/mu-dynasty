import { Component, afterNextRender, inject } from '@angular/core';
import {
  ActivatedRoute,
  Router,
  RouterLink,
  RouterLinkActive,
  RouterOutlet,
  type IsActiveMatchOptions,
} from '@angular/router';
import { Link } from '@shared/ui';
import { SETS_PATH, WIKI_PATH, pathOfOldHash } from './shared/wiki-paths';

/** A tab is current for its address whatever the query; most also for what hangs from it. */
function matching(paths: 'exact' | 'subset'): IsActiveMatchOptions {
  return { paths, queryParams: 'ignored', fragment: 'ignored', matrixParams: 'ignored' };
}

/** The frame of the wiki: its sections under the header of the site. */
@Component({
  selector: 'mu-wiki-layout',
  imports: [Link, RouterLink, RouterLinkActive, RouterOutlet],
  templateUrl: './wiki.layout.html',
  styleUrl: './wiki.layout.css',
})
export class WikiLayout {
  protected readonly sections = [
    { path: WIKI_PATH, label: $localize`Catálogo`, match: matching('exact') },
    { path: SETS_PATH, label: $localize`Sets`, match: matching('subset') },
    { path: `${WIKI_PATH}/ancient`, label: $localize`Ancient`, match: matching('subset') },
    {
      path: `${WIKI_PATH}/refinamiento`,
      label: $localize`Refinamiento`,
      match: matching('subset'),
    },
  ];

  constructor() {
    const router = inject(Router);
    const route = inject(ActivatedRoute);
    // The fragment never reaches the server: the address of the old wiki is read here, once.
    afterNextRender(() => {
      const path = pathOfOldHash(route.snapshot.fragment);
      if (path) void router.navigateByUrl(path, { replaceUrl: true });
    });
  }
}

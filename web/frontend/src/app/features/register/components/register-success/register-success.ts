import { Component, type ElementRef, afterNextRender, input, viewChild } from '@angular/core';
import { RouterLink } from '@angular/router';
import type { SitePhase } from '@data-access/models';
import { Button } from '@shared/ui/button';
import { Link, PreloadOnIntent } from '@shared/ui/link';

/** The welcome after the account is created, with what comes next. */
@Component({
  selector: 'mu-register-success',
  imports: [Button, Link, PreloadOnIntent, RouterLink],
  templateUrl: './register-success.html',
  styleUrl: './register-success.css',
})
export class RegisterSuccess {
  readonly loginName = input.required<string>();
  readonly phase = input.required<SitePhase>();
  readonly discordUrl = input.required<string | null>();

  private readonly heading = viewChild.required<ElementRef<HTMLElement>>('heading');

  constructor() {
    // The form the focus was in is gone.
    afterNextRender(() => {
      this.heading().nativeElement.focus();
    });
  }
}

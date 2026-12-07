import { DOCUMENT, Injectable, inject } from '@angular/core';

const OWNED = 'data-mu-head';

/** The elements of `<head>` that the Angular `Meta` and `Title` services do not cover. */
@Injectable({ providedIn: 'root' })
export class HeadService {
  private readonly document = inject(DOCUMENT);

  /** Sets, or removes with `null`, the single link of a relation. */
  setLink(rel: string, href: string | null): void {
    this.replace(`link[rel="${rel}"]`, href === null ? null : { tag: 'link', rel, href });
  }

  /** Sets, or removes with `null`, the structured data of the page. */
  setJsonLd(data: object | null): void {
    const selector = `script[type="application/ld+json"][${OWNED}]`;
    // Escaping `<` keeps a text of the data from closing the element in the server HTML.
    const text = data === null ? null : JSON.stringify(data).replace(/</g, '\\u003c');
    this.replace(
      selector,
      text === null ? null : { tag: 'script', type: 'application/ld+json', text },
    );
  }

  private replace(
    selector: string,
    next: ({ tag: string; text?: string } & Record<string, string | undefined>) | null,
  ): void {
    const current = this.document.head.querySelector(selector);
    // On hydration the data of the server render is already there.
    if (next?.text !== undefined && current?.textContent === next.text) return;
    current?.remove();
    if (!next) return;
    const { tag, text, ...attributes } = next;
    // Under Trusted Types a browser refuses text written into a script; crawlers read the
    // server render.
    const view = this.document.defaultView;
    if (text !== undefined && view && 'trustedTypes' in view) return;
    const element = this.document.createElement(tag);
    element.setAttribute(OWNED, '');
    for (const [name, value] of Object.entries(attributes)) {
      element.setAttribute(name, value ?? '');
    }
    // `appendChild`: the document of the server render has no `append`.
    if (text !== undefined) element.appendChild(this.document.createTextNode(text));
    this.document.head.appendChild(element);
  }
}

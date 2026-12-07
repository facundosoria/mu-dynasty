import { DOCUMENT, Injectable, inject } from '@angular/core';

export interface CustomProperty {
  readonly name: string;
  readonly value: string;
}

@Injectable({ providedIn: 'root' })
export class StylesheetService {
  private readonly document = inject(DOCUMENT);

  /** The custom properties declared by the style sheets whose name starts with a prefix. */
  customProperties(prefix: string): CustomProperty[] {
    const found = new Map<string, string>();
    const visit = (rules: CSSRuleList): void => {
      for (const rule of Array.from(rules)) {
        const { style, cssRules } = rule as Partial<CSSStyleRule>;
        for (const name of Array.from(style ?? [])) {
          if (name.startsWith(prefix)) {
            found.set(name, style?.getPropertyValue(name).trim() ?? '');
          }
        }
        if (cssRules) visit(cssRules);
      }
    };
    for (const sheet of Array.from(this.document.styleSheets)) {
      visit(sheet.cssRules);
    }
    return Array.from(found, ([name, value]) => ({ name, value }));
  }
}

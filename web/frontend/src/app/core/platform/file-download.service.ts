import { DOCUMENT, Injectable, inject } from '@angular/core';
import { injectIsServer } from './is-server';

/** Hands a file made in the browser to the user. Does nothing on the server. */
@Injectable({ providedIn: 'root' })
export class FileDownloadService {
  private readonly document = inject(DOCUMENT);
  private readonly isServer = injectIsServer();

  download(filename: string, mimeType: string, content: string): void {
    const view = this.document.defaultView;
    if (this.isServer || !view) return;
    const url = view.URL.createObjectURL(new Blob([content], { type: mimeType }));
    const link = this.document.createElement('a');
    link.href = url;
    link.download = filename;
    this.document.body.append(link);
    link.click();
    link.remove();
    view.URL.revokeObjectURL(url);
  }
}

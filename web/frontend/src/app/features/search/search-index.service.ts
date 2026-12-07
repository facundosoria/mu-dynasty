import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import MiniSearch, { type SearchResult } from 'minisearch';
import { firstValueFrom } from 'rxjs';
import {
  INDEX_OPTIONS,
  MANIFEST_FILE,
  SEARCH_DIRECTORY,
  type IndexedDocument,
  type SearchDocument,
  type SearchManifest,
} from './search-documents';

export interface SearchHit extends SearchDocument {
  /** The words of the document that matched, which are not what was typed when it had typos. */
  readonly terms: readonly string[];
}

function toHit(result: SearchResult): SearchHit {
  const { type, title, subtitle, url, icon, cells } = result as SearchResult & SearchDocument;
  return {
    id: String(result.id),
    type,
    title,
    subtitle,
    url,
    ...(icon && cells ? { icon, cells } : {}),
    terms: result.terms,
  };
}

/** The index of the search: downloaded when first asked for, and only once. */
@Injectable({ providedIn: 'root' })
export class SearchIndexService {
  private readonly http = inject(HttpClient);
  private index: MiniSearch<IndexedDocument> | null = null;
  private request: Promise<void> | null = null;

  /** Rejects when the index cannot be had; the next call tries again. */
  load(): Promise<void> {
    this.request ??= this.download().catch((error: unknown) => {
      this.request = null;
      throw error;
    });
    return this.request;
  }

  /** Best matches first. Nothing while the index is not loaded. */
  search(query: string): SearchHit[] {
    return this.index?.search(query).map(toHit) ?? [];
  }

  private async download(): Promise<void> {
    const manifest = await firstValueFrom(
      this.http.get<SearchManifest>(`${SEARCH_DIRECTORY}/${MANIFEST_FILE}`),
    );
    const json = await firstValueFrom(
      this.http.get(`${SEARCH_DIRECTORY}/${manifest.index}`, { responseType: 'text' }),
    );
    this.index = MiniSearch.loadJSON<IndexedDocument>(json, INDEX_OPTIONS);
  }
}

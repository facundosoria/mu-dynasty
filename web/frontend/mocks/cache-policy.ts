/** Cache-Control of each operation, the same the back will send (04-contrato.md §5). */
const POLICIES: readonly (readonly [RegExp, string])[] = [
  [/^\/api\/server\/status$/, 'public, max-age=10'],
  [/^\/api\/(site|server\/facts)$/, 'public, max-age=60, stale-while-revalidate=300'],
  [/^\/api\/(server\/info|downloads)$/, 'public, max-age=300, stale-while-revalidate=600'],
  [/^\/api\/events(\/next)?$/, 'public, max-age=30'],
  [/^\/api\/(news|pages|faq)(\/|$)/, 'public, max-age=300, stale-while-revalidate=3600'],
  [/^\/api\/(ranking\/|client\/manifest$)/, 'public, max-age=60'],
];

/** `getLaunch`, `createAccount` and every error are never stored. */
export function cacheControlFor(path: string, status: number): string {
  if (status >= 400) return 'no-store';
  return POLICIES.find(([pattern]) => pattern.test(path))?.[1] ?? 'no-store';
}

import { existsSync, readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { http, HttpResponse } from 'msw';
import { NONCE_TOKEN } from '../../src/server/nonce-token';
import {
  buildAnnouncement,
  buildContentPage,
  buildFaq,
  buildFaqItem,
  buildLink,
  buildNewsArticle,
  buildNewsPage,
  buildNewsSummary,
  buildSiteSettings,
  buildTocEntry,
} from '../../src/testing/factories';
import { defineScenario } from '../scenario';

/** Where the last build left its placeholder, next to the server that replaces it. */
const BUILT_PLACEHOLDER = fileURLToPath(
  new URL('../../dist/frontend/server/nonce-placeholder', import.meta.url),
);

/** Every payload sets this global if it ever runs. */
export const XSS_MARK = '__muXss';

/** The worst case: whoever writes the data knows the placeholder of the build. */
export function noncePlaceholder(): string {
  return existsSync(BUILT_PLACEHOLDER)
    ? readFileSync(BUILT_PLACEHOLDER, 'utf8').trim()
    : NONCE_TOKEN;
}

/** A text that tries to leave its element, to run on error and to borrow the nonce. */
export function hostileText(): string {
  return `</script><script>${XSS_MARK}=1</script><i ${noncePlaceholder()}>`;
}

/** The body the back end should never send: as if its sanitizer had failed. */
export function hostileHtml(): string {
  const placeholder = noncePlaceholder();
  return [
    `<p>${placeholder}</p>`,
    `<script>${XSS_MARK}=2</script>`,
    `<script nonce="${placeholder}">${XSS_MARK}=3</script>`,
    `<img src="/missing.png" alt="" onerror="${XSS_MARK}=4">`,
    `<p><a href="javascript:${XSS_MARK}=5">enlace</a></p>`,
    `<style nonce="${placeholder}">body{display:none}</style>`,
  ].join('');
}

function summary(): ReturnType<typeof buildNewsSummary> {
  return buildNewsSummary({ title: hostileText(), excerpt: hostileText() });
}

/** Titles, excerpts and bodies that try to inject script. */
export const xss = defineScenario('xss', [
  http.get('*/api/site', () =>
    HttpResponse.json(
      buildSiteSettings({
        tagline: hostileText(),
        announcement: buildAnnouncement({
          kind: 'info',
          text: hostileText(),
          link: buildLink({ label: '<img src=x onerror=a()>' }),
        }),
      }),
    ),
  ),
  http.get('*/api/news', () => HttpResponse.json(buildNewsPage({ items: [summary()] }))),
  http.get('*/api/news/:slug', () =>
    HttpResponse.json(
      buildNewsArticle({ ...summary(), bodyHtml: hostileHtml(), related: [summary()] }),
    ),
  ),
  http.get('*/api/pages/:slug', () =>
    HttpResponse.json(
      buildContentPage({
        title: hostileText(),
        toc: [buildTocEntry({ text: hostileText() })],
        bodyHtml: hostileHtml(),
      }),
    ),
  ),
  http.get('*/api/faq', () =>
    HttpResponse.json(
      buildFaq({
        items: [buildFaqItem({ question: hostileText(), answerHtml: hostileHtml() })],
      }),
    ),
  ),
]);

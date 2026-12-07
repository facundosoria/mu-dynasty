const NOTICE = /<aside\b[^>]*>[\s\S]*?<\/aside>/g;
/** The tags that open and close lists and their points; the rest of the text is left alone. */
const LIST_TAG = /<(\/?)(ol|ul|li)\b[^>]*>/g;

/**
 * The first points of the first numbered list of the rules, with the notices of the page. It
 * works on the sanitised text, so the server renders it too, and counts only the points of that
 * list, not those of the lists inside them. A page without a numbered list is shown whole.
 */
export function rulesExcerpt(html: string, points: number): string {
  const start = html.indexOf('<ol');
  if (start < 0) return html;
  const notices = (html.match(NOTICE) ?? []).join('');
  const list = html.slice(start);
  let depth = 0;
  let seen = 0;
  for (const tag of list.matchAll(LIST_TAG)) {
    const [text, closing, name] = tag;
    const end = tag.index + text.length;
    if (name !== 'li') {
      depth += closing ? -1 : 1;
      if (depth === 0) return notices + list.slice(0, end);
    } else if (closing && depth === 1) {
      seen += 1;
      if (seen === points) return `${notices}${list.slice(0, end)}</ol>`;
    }
  }
  return html;
}

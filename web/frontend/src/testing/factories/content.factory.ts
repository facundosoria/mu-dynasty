import type { ContentPage, Faq, FaqItem, TocEntry } from '../../app/data-access/models';
import { factory } from './factory';

export const buildTocEntry = factory<TocEntry>(() => ({
  id: 'cuentas',
  text: 'Cuentas',
  level: 2,
}));

export const buildContentPage = factory<ContentPage>(() => ({
  slug: 'reglas',
  title: 'Reglas del servidor',
  updatedAt: '2026-11-30T00:00:00Z',
  toc: [buildTocEntry()],
  bodyHtml: '<h2 id="cuentas">Cuentas</h2><p>Una cuenta por persona.</p>',
}));

export const buildFaqItem = factory<FaqItem>(() => ({
  id: 'es-gratis',
  topic: 'general',
  question: '¿Es gratis?',
  answerHtml: '<p>Sí. Jugar es gratis.</p>',
  featured: true,
}));

export const buildFaq = factory<Faq>(() => ({ items: [buildFaqItem()] }));

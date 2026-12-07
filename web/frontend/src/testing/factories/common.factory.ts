import type { Image, Link, PageMeta } from '../../app/data-access/models';
import { factory } from './factory';

export const buildLink = factory<Link>(() => ({ label: 'Pre-registrate', href: '/registro' }));

export const buildImage = factory<Image>(() => ({
  src: '/img/news/gran-apertura.avif',
  alt: 'La elfa de MU Dynasty frente a la tormenta',
  width: 1280,
  height: 720,
}));

export const buildPageMeta = factory<PageMeta>(() => ({
  page: 1,
  size: 12,
  totalItems: 1,
  totalPages: 1,
}));

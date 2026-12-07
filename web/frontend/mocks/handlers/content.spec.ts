import { getResponse } from 'msw';
import { describe, expect, it } from 'vitest';
import type { ContentPage, Faq } from '../../src/app/data-access/models';
import type { ScenarioName } from '../scenario';
import { contentHandlers } from './content';

async function ask(path: string, scenario: ScenarioName = 'live'): Promise<Response> {
  const request = new Request(`http://mock/api${path}`, {
    headers: { cookie: `mu_scenario=${scenario}` },
  });
  const response = await getResponse([...contentHandlers], request);
  if (!response) throw new Error(`Nothing answers ${path}`);
  return response;
}

const questions = async (query: string, scenario?: ScenarioName): Promise<Faq['items']> =>
  ((await (await ask(`/faq${query}`, scenario)).json()) as Faq).items;

describe('content handlers', () => {
  it.each(['sistema', 'reglas', 'terminos', 'privacidad'])('serves the page %s', async (slug) => {
    const response = await ask(`/pages/${slug}`);

    expect(response.status).toBe(200);
    expect(((await response.json()) as ContentPage).slug).toBe(slug);
  });

  it('answers 404 outside the list of pages', async () => {
    const response = await ask('/pages/otra');

    expect(response.status).toBe(404);
    expect(await response.json()).toMatchObject({ code: 'not-found' });
  });

  it('filters the questions by topic and by the home page', async () => {
    expect((await questions('?topic=descargas')).map((item) => item.topic)).toEqual(
      Array(4).fill('descargas'),
    );
    expect(await questions('?featured=true')).toHaveLength(5);
    expect(await questions('?featured=false&topic=general')).toHaveLength(0);
    expect((await questions('')).length).toBeGreaterThanOrEqual(12);
  });

  it('has no questions in the empty scenario', async () => {
    expect(await questions('', 'empty')).toEqual([]);
  });
});

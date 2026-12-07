import { http, HttpResponse, type RequestHandler } from 'msw';
import type { ZodType } from 'zod';
import {
  GetCharacterRankQueryParams,
  ListCharacterRankingQueryParams,
  ListGuildRankingQueryParams,
  ListPkRankingQueryParams,
} from '../../src/app/data-access/generated/schemas/ranking/ranking.zod';
import type { FieldError } from '../../src/app/data-access/models';
import { buildValidationProblemDetail } from '../../src/testing/factories';
import {
  buildRankingWorld,
  characterRankingPage,
  EMPTY_RANKING_WORLD,
  guildRankingPage,
  pkRankingPage,
  rankedCharacters,
  type RankingWorld,
} from '../fixtures/ranking';
import { scenarioFromRequest, type ScenarioName } from '../scenario';
import { problemResponse } from './problem';

/**
 * How old the cached ranking is: three minutes, and a few seconds so that a page rendered a
 * moment before this answer still reads «hace 3 min».
 */
export const RANKING_AGE_MS = 3 * 60_000 + 5_000;

const WITHOUT_RANKING: readonly ScenarioName[] = ['pre-launch', 'pre-launch-confirmed', 'empty'];

const WORLD = buildRankingWorld();

function listedWorld(scenario: ScenarioName): RankingWorld {
  return WITHOUT_RANKING.includes(scenario) ? EMPTY_RANKING_WORLD : WORLD;
}

function updatedAt(): string {
  return new Date(Date.now() - RANKING_AGE_MS).toISOString();
}

/** Query values are text: numbers and booleans are read back before the validation. */
function readQuery(url: URL): Record<string, unknown> {
  return Object.fromEntries(
    [...url.searchParams].map(([name, value]): [string, unknown] => {
      if (/^\d+$/.test(value)) return [name, Number(value)];
      if (value === 'true' || value === 'false') return [name, value === 'true'];
      return [name, value];
    }),
  );
}

/** Answers with what `build` makes of a valid query, or with the validation problem. */
function answer<T>(
  request: Request,
  schema: ZodType<T>,
  build: (query: T, scenario: ScenarioName) => Response,
): Response {
  const url = new URL(request.url);
  const query = schema.safeParse(readQuery(url));
  if (query.success) return build(query.data, scenarioFromRequest(request));
  const fields = new Set(query.error.issues.map((issue) => String(issue.path[0])));
  const errors: FieldError[] = [...fields].map((field) => ({
    field,
    code: 'range',
    message: 'Usá un valor permitido.',
  }));
  return problemResponse(buildValidationProblemDetail({ instance: url.pathname, errors }));
}

export const rankingHandlers: readonly RequestHandler[] = [
  http.get('*/api/ranking/characters', ({ request }) =>
    answer(request, ListCharacterRankingQueryParams, (query, scenario) =>
      HttpResponse.json(
        characterRankingPage(listedWorld(scenario), {
          family: query.class,
          online: query.online,
          page: query.page,
          size: query.size,
          updatedAt: updatedAt(),
          onlineKnown: scenario !== 'live-offline',
        }),
      ),
    ),
  ),
  // The search finds the characters of the sample server in every scenario, also in those
  // that list nobody: the contract test asks for one of them everywhere.
  http.get<{ name: string }>('*/api/ranking/characters/:name', ({ request, params }) =>
    answer(request, GetCharacterRankQueryParams, (query) => {
      const wanted = params.name.toLowerCase();
      const entry = rankedCharacters(WORLD, { family: query.class }).find(
        (character) => character.name.toLowerCase() === wanted,
      );
      if (entry) return HttpResponse.json(entry);
      return problemResponse({
        type: 'https://mudynasty.example/problems/not-found',
        title: 'No encontramos a ese personaje',
        status: 404,
        code: 'not-found',
        instance: new URL(request.url).pathname,
      });
    }),
  ),
  http.get('*/api/ranking/guilds', ({ request }) =>
    answer(request, ListGuildRankingQueryParams, (query, scenario) =>
      HttpResponse.json(
        guildRankingPage(listedWorld(scenario), { ...query, updatedAt: updatedAt() }),
      ),
    ),
  ),
  http.get('*/api/ranking/pk', ({ request }) =>
    answer(request, ListPkRankingQueryParams, (query, scenario) =>
      HttpResponse.json(pkRankingPage(listedWorld(scenario), { ...query, updatedAt: updatedAt() })),
    ),
  ),
];

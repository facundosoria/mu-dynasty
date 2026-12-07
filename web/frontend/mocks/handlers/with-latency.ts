import { delay, type DefaultBodyType, type HttpResponseResolver, type PathParams } from 'msw';
import { scenarioFromRequest, type ScenarioName } from '../scenario';

export const LATENCY_MS = 120;
export const SLOW_LATENCY_MS = 2500;

export function latencyFor(scenario: ScenarioName): number {
  return scenario === 'slow' ? SLOW_LATENCY_MS : LATENCY_MS;
}

/**
 * Delays a resolver as a real network would. `handlersFor` already applies it once to every
 * request, so handlers must not wrap their own resolvers again.
 */
export function withLatency<
  Params extends PathParams = PathParams,
  RequestBody extends DefaultBodyType = DefaultBodyType,
  ResponseBody extends DefaultBodyType = undefined,
>(
  resolver: HttpResponseResolver<Params, RequestBody, ResponseBody>,
): HttpResponseResolver<Params, RequestBody, ResponseBody> {
  return async (info) => {
    await delay(latencyFor(scenarioFromRequest(info.request)));
    return resolver(info);
  };
}

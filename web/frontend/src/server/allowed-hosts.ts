/**
 * The hosts the render answers to come from `NG_ALLOWED_HOSTS`, which Angular reads by itself,
 * so the build holds no domain. A server of the real site without them would refuse every page
 * while `/healthz` kept saying all is well: it does not start.
 */
export function requireAllowedHosts(value: string | undefined): void {
  const hosts = (value ?? '')
    .split(',')
    .map((host) => host.trim())
    .filter((host) => host !== '');
  if (hosts.length === 0) {
    throw new Error('NG_ALLOWED_HOSTS is empty: list the host names the site answers to');
  }
  if (hosts.includes('*')) {
    throw new Error('NG_ALLOWED_HOSTS cannot be "*": list the host names the site answers to');
  }
}

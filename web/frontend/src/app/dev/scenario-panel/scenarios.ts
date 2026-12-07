/** The scenarios of the mock server; a test of `tools/` keeps the names in step with it. */
export const SCENARIO_OPTIONS = [
  {
    name: 'pre-launch',
    description: $localize`Antes de la apertura, fecha a confirmar. Por defecto.`,
  },
  {
    name: 'pre-launch-confirmed',
    description: $localize`Antes de la apertura, fecha confirmada, faltan 3 días.`,
  },
  { name: 'launch-imminent', description: $localize`Faltan 20 segundos para abrir.` },
  { name: 'live', description: $localize`Servidor en línea, con jugadores y ranking.` },
  { name: 'live-offline', description: $localize`Después de la apertura, servidor caído.` },
  { name: 'maintenance', description: $localize`En mantenimiento, con su aviso.` },
  { name: 'empty', description: $localize`Sin noticias, eventos, ranking ni parche.` },
  { name: 'errors', description: $localize`Todas las lecturas fallan con un error 500.` },
  { name: 'network-down', description: $localize`El servidor de mocks corta la conexión.` },
  { name: 'slow', description: $localize`Respuestas con 2,5 segundos de demora.` },
  { name: 'registration-closed', description: $localize`El registro está cerrado.` },
  { name: 'launcher', description: $localize`Con el launcher disponible.` },
  { name: 'xss', description: $localize`Textos y cuerpos que intentan inyectar código.` },
  { name: 'turnstile-fails', description: $localize`La verificación contra bots falla siempre.` },
] as const;

export const SCENARIO_COOKIE = 'mu_scenario';
export const DEFAULT_SCENARIO = 'pre-launch';

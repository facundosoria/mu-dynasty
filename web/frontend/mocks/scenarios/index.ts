import type { Scenario, ScenarioName } from '../scenario';
import { preLaunch } from './pre-launch';
import { preLaunchConfirmed } from './pre-launch-confirmed';
import { launchImminent } from './launch-imminent';
import { live } from './live';
import { liveOffline } from './live-offline';
import { maintenance } from './maintenance';
import { empty } from './empty';
import { errors } from './errors';
import { networkDown } from './network-down';
import { slow } from './slow';
import { registrationClosed } from './registration-closed';
import { launcher } from './launcher';
import { xss } from './xss';
import { turnstileFails } from './turnstile-fails';

export const SCENARIOS: Record<ScenarioName, Scenario> = {
  'pre-launch': preLaunch,
  'pre-launch-confirmed': preLaunchConfirmed,
  'launch-imminent': launchImminent,
  live: live,
  'live-offline': liveOffline,
  maintenance: maintenance,
  empty: empty,
  errors: errors,
  'network-down': networkDown,
  slow: slow,
  'registration-closed': registrationClosed,
  launcher: launcher,
  xss: xss,
  'turnstile-fails': turnstileFails,
};

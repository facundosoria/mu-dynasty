import type {
  ClassFamily,
  PlayerCommand,
  Rate,
  ServerInfo,
} from '../../src/app/data-access/models';
import {
  buildClassLine,
  buildPlayerCommand,
  buildRate,
  buildServerInfo,
} from '../../src/testing/factories';

/** What is not decided yet is said so, never made up. */
const TO_CONFIRM = 'A confirmar';

function rate(key: string, label: string, value: string, note: string | null = null): Rate {
  return buildRate({ key, label, value, note });
}

const RATES: readonly Rate[] = [
  rate('experience', 'Experiencia', '500%'),
  rate('master-experience', 'Experiencia master', '20%'),
  rate('drop', 'Drop', '70%'),
  rate('max-level', 'Nivel máximo', '400'),
  rate('max-master-level', 'Nivel master máximo', '400'),
  rate('resets', 'Resets', 'Sin resets', 'El progreso es por nivel y nivel master.'),
  rate('zen', 'Zen', TO_CONFIRM),
  rate('points-per-level', 'Puntos por nivel', TO_CONFIRM),
];

/** The seven families of Season 6 with their evolutions. */
const CLASSES: readonly [ClassFamily, string, string[]][] = [
  ['dw', 'Dark Wizard', ['Soul Master', 'Grand Master']],
  ['dk', 'Dark Knight', ['Blade Knight', 'Blade Master']],
  ['elf', 'Fairy Elf', ['Muse Elf', 'High Elf']],
  ['mg', 'Magic Gladiator', ['Duel Master']],
  ['dl', 'Dark Lord', ['Lord Emperor']],
  ['sum', 'Summoner', ['Bloody Summoner', 'Dimension Master']],
  ['rf', 'Rage Fighter', ['Fist Master']],
];

const MAPS = [
  'Lorencia',
  'Noria',
  'Devias',
  'Dungeon',
  'Lost Tower',
  'Atlans',
  'Tarkan',
  'Icarus',
  'Aida',
  'Crywolf',
  'Kanturu',
  'Elvenland',
  'Karutan',
  'Vulcanus',
  'Raklion',
  'Swamp of Peace',
];

function command(
  name: string,
  usage: string,
  description: string,
  cost: string | null = null,
): PlayerCommand {
  return buildPlayerCommand({ command: name, usage, description, cost });
}

/** The commands a player can use; those of game masters are not published. */
const COMMANDS: readonly PlayerCommand[] = [
  command('/add', '/add <stat> <n>', 'Reparte puntos en el stat que elijas.'),
  command('/addstr', '/addstr <n>', 'Suma puntos de fuerza.'),
  command('/addagi', '/addagi <n>', 'Suma puntos de agilidad.'),
  command('/addvit', '/addvit <n>', 'Suma puntos de vitalidad.'),
  command('/addene', '/addene <n>', 'Suma puntos de energía.'),
  command('/addcmd', '/addcmd <n>', 'Suma puntos de comando.'),
  command('/move', '/move <mapa>', 'Viajá a un mapa.'),
  command('/post', '/post <mensaje>', 'Manda un mensaje a todo el servidor.', TO_CONFIRM),
  command('/world', '/world <mensaje>', 'Escribe en el chat global.'),
  command('/pkclear', '/pkclear', 'Limpia el estado PK.', TO_CONFIRM),
  command('/openware', '/openware', 'Abre el baúl.'),
  command('/clearinv', '/clearinv', 'Vacía el inventario.'),
  command('/offlevel', '/offlevel', 'Seguí subiendo de nivel desconectado.'),
  command('/war', '/war <guild>', 'Declara una guerra de guild.'),
  command('/battlesoccer', '/battlesoccer <guild>', 'Desafía a una guild a Battle Soccer.'),
  command('/shopprice', '/shopprice', 'Pone el precio de venta de un item.'),
  command('/waiting', '/waiting', 'Muestra los items pendientes de entrega.'),
  command('/npc', '/npc', 'Ayuda sobre los personajes no jugables.'),
  command('/list', '/list', 'Lista lo que podés consultar.'),
  command('/help', '/help', 'Muestra la ayuda de los comandos.'),
  command('/language', '/language', 'Cambia el idioma de los mensajes.'),
  command('/discord', '/discord', 'Muestra el enlace de Discord.'),
];

export function serverInfo(): ServerInfo {
  return buildServerInfo({
    rates: [...RATES],
    classes: CLASSES.map(([family, name, evolutions]) =>
      buildClassLine({ family, name, evolutions }),
    ),
    maps: [...MAPS],
    commands: [...COMMANDS],
  });
}

import { Injectable } from '@angular/core';

/** A version 4 UUID from random bytes, for pages served without a secure context. */
function uuidFromRandomValues(): string {
  const bytes = crypto.getRandomValues(new Uint8Array(16));
  const hex = Array.from(bytes, (byte, index) => {
    const versioned = index === 6 ? (byte & 0x0f) | 0x40 : byte;
    const value = index === 8 ? (byte & 0x3f) | 0x80 : versioned;
    return value.toString(16).padStart(2, '0');
  }).join('');
  return hex.replace(/^(.{8})(.{4})(.{4})(.{4})(.{12})$/, '$1-$2-$3-$4-$5');
}

@Injectable({ providedIn: 'root' })
export class IdService {
  uuid(): string {
    // `randomUUID` only exists on HTTPS and localhost; the site is also tried over the LAN.
    const source: Partial<Crypto> = crypto;
    return source.randomUUID ? crypto.randomUUID() : uuidFromRandomValues();
  }
}

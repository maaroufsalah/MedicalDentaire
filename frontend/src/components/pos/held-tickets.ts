'use client';

import type { HeldTicket } from './types';

/**
 * Tickets put on hold stay on this till (browser storage, per register): a customer who steps away is served
 * again at the same counter. Nothing is reserved or recorded on the server until the ticket is paid.
 */
const key = (registerId: string) => `md.pos.held.${registerId}`;

export function readHeld(registerId: string): HeldTicket[] {
  try {
    const raw = localStorage.getItem(key(registerId));
    return raw ? (JSON.parse(raw) as HeldTicket[]) : [];
  } catch {
    return [];
  }
}

export function writeHeld(registerId: string, tickets: HeldTicket[]) {
  try {
    if (tickets.length === 0) localStorage.removeItem(key(registerId));
    else localStorage.setItem(key(registerId), JSON.stringify(tickets));
  } catch {
    /* storage unavailable: holding simply does not survive a reload */
  }
}

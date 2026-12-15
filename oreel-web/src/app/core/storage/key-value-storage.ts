import { isPlatformBrowser } from '@angular/common';
import { Injectable, PLATFORM_ID, inject } from '@angular/core';

/**
 * Persistence abstraction. Stores and services depend on this, never on
 * window.localStorage directly, so they run unchanged under SSR, in tests,
 * and later against a server-synced store.
 */
@Injectable({ providedIn: 'root', useFactory: () => inject(BrowserKeyValueStorage) })
export abstract class KeyValueStorage {
  abstract get(key: string): string | null;
  abstract set(key: string, value: string): void;
  abstract remove(key: string): void;
}

/** localStorage-backed implementation; a silent no-op on the server or when storage is blocked. */
@Injectable({ providedIn: 'root' })
export class BrowserKeyValueStorage implements KeyValueStorage {
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));

  get(key: string): string | null {
    if (!this.isBrowser) return null;
    try {
      return localStorage.getItem(key);
    } catch {
      return null;
    }
  }

  set(key: string, value: string): void {
    if (!this.isBrowser) return;
    try {
      localStorage.setItem(key, value);
    } catch {
      /* private mode / quota — keep the value in memory only */
    }
  }

  remove(key: string): void {
    if (!this.isBrowser) return;
    try {
      localStorage.removeItem(key);
    } catch {
      /* storage blocked: nothing to remove */
    }
  }
}

/** In-memory implementation for tests. */
export class MemoryKeyValueStorage implements KeyValueStorage {
  private readonly map = new Map<string, string>();

  get(key: string): string | null {
    return this.map.get(key) ?? null;
  }

  set(key: string, value: string): void {
    this.map.set(key, value);
  }

  remove(key: string): void {
    this.map.delete(key);
  }
}

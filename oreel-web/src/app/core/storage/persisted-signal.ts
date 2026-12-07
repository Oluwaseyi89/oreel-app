import { Signal, WritableSignal, afterNextRender, effect, inject, signal } from '@angular/core';
import { KeyValueStorage } from './key-value-storage';

export interface PersistedSignal<T> extends WritableSignal<T> {
  /** True once the stored value has been read (always after hydration). */
  readonly loaded: Signal<boolean>;
}

/**
 * A writable signal mirrored to KeyValueStorage.
 *
 * The stored value is read only after the first render, so server-rendered markup
 * and the first client render always agree (no hydration mismatch). Writes are
 * persisted only after that load, so the initial value never clobbers saved data.
 *
 * Must be called in an injection context.
 */
export function persistedSignal<T>(
  key: string,
  initial: T,
  parse: (raw: unknown) => T | null,
): PersistedSignal<T> {
  const storage = inject(KeyValueStorage);
  const state = signal<T>(initial);
  const loaded = signal(false);

  afterNextRender(() => {
    const raw = storage.get(key);
    if (raw !== null) {
      let decoded: unknown = raw;
      try {
        decoded = JSON.parse(raw);
      } catch {
        /* legacy plain-string value */
      }
      const value = parse(decoded);
      if (value !== null) state.set(value);
    }
    loaded.set(true);
  });

  effect(() => {
    const value = state();
    if (loaded()) storage.set(key, JSON.stringify(value));
  });

  return Object.assign(state, { loaded: loaded.asReadonly() });
}

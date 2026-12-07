import { DOCUMENT } from '@angular/common';
import { Injectable, afterNextRender, computed, effect, inject, signal } from '@angular/core';
import { persistedSignal } from '../storage/persisted-signal';

export type ThemePreference = 'light' | 'dark' | 'system';
export type ResolvedTheme = 'light' | 'dark';

const META_COLORS: Record<ResolvedTheme, string> = { light: '#FAF7F3', dark: '#1C120E' };
const isPreference = (v: unknown): v is ThemePreference => v === 'light' || v === 'dark' || v === 'system';

/**
 * Light (neon red on pearl white) / dark (chocolate) theme switching.
 * index.html applies the stored theme before first paint; this service keeps it
 * in sync afterwards and follows the OS setting while the preference is "system".
 */
@Injectable({ providedIn: 'root' })
export class ThemeService {
  private readonly doc = inject(DOCUMENT);
  private readonly stored = persistedSignal<ThemePreference>('oreel-theme', 'system', (v) =>
    isPreference(v) ? v : null,
  );
  private readonly systemDark = signal(false);

  readonly preference = this.stored.asReadonly();
  readonly resolved = computed<ResolvedTheme>(() => {
    const pref = this.stored();
    if (pref === 'system') return this.systemDark() ? 'dark' : 'light';
    return pref;
  });

  constructor() {
    afterNextRender(() => {
      const mq = matchMedia('(prefers-color-scheme: dark)');
      this.systemDark.set(mq.matches);
      mq.addEventListener('change', (e) => this.systemDark.set(e.matches));
    });

    effect(() => {
      const theme = this.resolved();
      // Until the stored preference is loaded, index.html's pre-paint script owns data-theme.
      if (!this.stored.loaded()) return;
      this.doc.documentElement.setAttribute('data-theme', theme);
      this.doc
        .querySelectorAll<HTMLMetaElement>('meta[name="theme-color"]')
        .forEach((m) => m.setAttribute('content', META_COLORS[theme]));
    });
  }

  set(pref: ThemePreference): void {
    this.stored.set(pref);
  }

  toggle(): void {
    this.set(this.resolved() === 'dark' ? 'light' : 'dark');
  }
}

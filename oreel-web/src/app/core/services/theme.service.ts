import { DOCUMENT, isPlatformBrowser } from '@angular/common';
import { Injectable, PLATFORM_ID, afterNextRender, computed, effect, inject, signal } from '@angular/core';

export type ThemePreference = 'light' | 'dark' | 'system';
export type ResolvedTheme = 'light' | 'dark';

const STORAGE_KEY = 'oreel-theme';
const META_COLORS: Record<ResolvedTheme, string> = { light: '#FFF7FA', dark: '#1C120E' };

/**
 * Light (pink) / dark (chocolate) theme switching.
 * index.html applies the stored theme before first paint; this service keeps it
 * in sync afterwards and follows the OS setting while the preference is "system".
 */
@Injectable({ providedIn: 'root' })
export class ThemeService {
  private readonly doc = inject(DOCUMENT);
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));

  readonly preference = signal<ThemePreference>('system');
  private readonly systemDark = signal(false);
  /** Until loaded, index.html's pre-paint script owns data-theme; we must not overwrite it. */
  private readonly loaded = signal(false);

  readonly resolved = computed<ResolvedTheme>(() => {
    const pref = this.preference();
    if (pref === 'system') return this.systemDark() ? 'dark' : 'light';
    return pref;
  });

  constructor() {
    afterNextRender(() => {
      const mq = matchMedia('(prefers-color-scheme: dark)');
      this.systemDark.set(mq.matches);
      mq.addEventListener('change', (e) => this.systemDark.set(e.matches));
      this.preference.set(this.readStored());
      this.loaded.set(true);
    });

    effect(() => {
      const theme = this.resolved();
      if (!this.loaded()) return;
      const root = this.doc.documentElement;
      root.setAttribute('data-theme', theme);
      this.doc
        .querySelectorAll<HTMLMetaElement>('meta[name="theme-color"]')
        .forEach((m) => m.setAttribute('content', META_COLORS[theme]));
    });
  }

  set(pref: ThemePreference): void {
    this.preference.set(pref);
    if (this.isBrowser) {
      try {
        localStorage.setItem(STORAGE_KEY, pref);
      } catch {
        /* storage unavailable (private mode) — keep in memory only */
      }
    }
  }

  toggle(): void {
    this.set(this.resolved() === 'dark' ? 'light' : 'dark');
  }

  private readStored(): ThemePreference {
    try {
      const v = localStorage.getItem(STORAGE_KEY);
      return v === 'light' || v === 'dark' ? v : 'system';
    } catch {
      return 'system';
    }
  }
}

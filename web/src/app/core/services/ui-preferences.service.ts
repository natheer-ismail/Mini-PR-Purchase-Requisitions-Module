import { DOCUMENT } from '@angular/common';
import { Injectable, inject, signal } from '@angular/core';

export type ThemeMode = 'light' | 'dark';
export type UiLanguage = 'ar' | 'en';

const THEME_STORAGE_KEY = 'minipr_theme';
const LANG_STORAGE_KEY = 'minipr_lang';

/**
 * Signal-backed UI preferences service for Dark/Light theme and mock language switch.
 */
@Injectable({ providedIn: 'root' })
export class UiPreferencesService {
  private readonly document = inject(DOCUMENT);

  private readonly themeSignal = signal<ThemeMode>(this.readInitialTheme());
  private readonly languageSignal = signal<UiLanguage>(this.readInitialLanguage());

  readonly theme = this.themeSignal.asReadonly();
  readonly language = this.languageSignal.asReadonly();

  constructor() {
    this.applyTheme(this.themeSignal());
  }

  toggleTheme(): void {
    const next: ThemeMode = this.themeSignal() === 'light' ? 'dark' : 'light';
    this.themeSignal.set(next);
    this.applyTheme(next);
    this.safeStore(THEME_STORAGE_KEY, next);
  }

  setLanguage(lang: UiLanguage): void {
    if (this.languageSignal() === lang) {
      return;
    }
    this.languageSignal.set(lang);
    this.safeStore(LANG_STORAGE_KEY, lang);
  }

  private applyTheme(mode: ThemeMode): void {
    const root = this.document.documentElement;
    if (mode === 'dark') {
      root.setAttribute('data-theme', 'dark');
    } else {
      root.removeAttribute('data-theme');
    }
  }

  private readInitialTheme(): ThemeMode {
    try {
      const saved = globalThis.localStorage?.getItem(THEME_STORAGE_KEY);
      if (saved === 'dark' || saved === 'light') {
        return saved;
      }
    } catch {
      // Ignore storage access errors
    }
    return 'light';
  }

  private readInitialLanguage(): UiLanguage {
    try {
      const saved = globalThis.localStorage?.getItem(LANG_STORAGE_KEY);
      if (saved === 'ar' || saved === 'en') {
        return saved;
      }
    } catch {
      // Ignore storage access errors
    }
    return 'ar';
  }

  private safeStore(key: string, value: string): void {
    try {
      globalThis.localStorage?.setItem(key, value);
    } catch {
      // Ignore storage access errors
    }
  }
}

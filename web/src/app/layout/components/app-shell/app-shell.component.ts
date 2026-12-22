import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { UiLanguage, UiPreferencesService } from '../../../core/services/ui-preferences.service';
import { ErrorBannerComponent } from '../../../shared/components/error-banner/error-banner.component';

@Component({
  selector: 'app-shell',
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive, ErrorBannerComponent],
  templateUrl: './app-shell.component.html',
  styleUrl: './app-shell.component.scss',
})
export class AppShellComponent {
  private readonly uiPreferences = inject(UiPreferencesService);

  protected readonly sidebarOpen = signal(false);
  protected readonly theme = this.uiPreferences.theme;
  protected readonly language = this.uiPreferences.language;
  protected readonly isDark = computed(() => this.theme() === 'dark');

  protected readonly mockUser = {
    name: 'أحمد المنصور',
    role: 'مدير المشتريات',
  };

  protected toggleSidebar(): void {
    this.sidebarOpen.update((open) => !open);
  }

  protected closeSidebar(): void {
    this.sidebarOpen.set(false);
  }

  protected toggleTheme(): void {
    this.uiPreferences.toggleTheme();
  }

  protected setLanguage(lang: UiLanguage): void {
    this.uiPreferences.setLanguage(lang);
  }
}

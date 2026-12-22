import { Component, inject } from '@angular/core';
import { ApiErrorService } from '../../../core/services/api-error.service';

@Component({
  selector: 'app-error-banner',
  standalone: true,
  template: `
    @if (error(); as err) {
      <div class="error-banner" role="alert">
        <div class="error-banner__content">
          <strong class="error-banner__title">{{ err.title }}</strong>
          <p class="error-banner__message">{{ err.message }}</p>
        </div>
        <button
          type="button"
          class="error-banner__close"
          aria-label="إغلاق التنبيه"
          (click)="dismiss()"
        >
          ×
        </button>
      </div>
    }
  `,
  styles: [
    `
      .error-banner {
        display: flex;
        align-items: flex-start;
        justify-content: space-between;
        gap: var(--space-4);
        margin-bottom: var(--space-5);
        padding: var(--space-4);
        background-color: var(--color-danger-bg);
        border: 1px solid var(--color-danger-border);
        border-radius: var(--radius-md);
        color: var(--color-danger);
      }

      .error-banner__title {
        display: block;
        font-size: 0.95rem;
        margin-bottom: var(--space-1);
      }

      .error-banner__message {
        margin: 0;
        font-size: 0.9rem;
        color: var(--color-text-secondary);
      }

      .error-banner__close {
        background: transparent;
        border: none;
        color: var(--color-danger);
        font-size: 1.25rem;
        line-height: 1;
        cursor: pointer;
        padding: var(--space-1) var(--space-2);
        border-radius: var(--radius-sm);
      }

      .error-banner__close:hover {
        background-color: rgba(220, 38, 38, 0.08);
      }
    `,
  ],
})
export class ErrorBannerComponent {
  private readonly apiErrorService = inject(ApiErrorService);

  protected readonly error = this.apiErrorService.currentError;

  protected dismiss(): void {
    this.apiErrorService.clear();
  }
}

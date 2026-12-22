import { Component, input, output } from '@angular/core';

@Component({
  selector: 'app-confirm-dialog',
  standalone: true,
  template: `
    @if (open()) {
      <div class="dialog-backdrop" (click)="onCancel()">
        <div
          class="dialog-panel"
          role="dialog"
          aria-modal="true"
          [attr.aria-label]="title()"
          (click)="$event.stopPropagation()"
        >
          <h3 class="dialog-panel__title">{{ title() }}</h3>
          <p class="dialog-panel__message">{{ message() }}</p>
          <div class="dialog-panel__actions">
            <button
              type="button"
              class="btn btn--ghost"
              [disabled]="busy()"
              (click)="onCancel()"
            >
              {{ cancelLabel() }}
            </button>
            <button
              type="button"
              class="btn"
              [class.btn--danger]="variant() === 'danger'"
              [class.btn--primary]="variant() !== 'danger'"
              [disabled]="busy()"
              (click)="confirmed.emit()"
            >
              {{ busy() ? 'جارٍ التنفيذ...' : confirmLabel() }}
            </button>
          </div>
        </div>
      </div>
    }
  `,
  styles: [
    `
      .dialog-backdrop {
        position: fixed;
        inset: 0;
        background-color: rgba(15, 23, 42, 0.5);
        display: flex;
        align-items: center;
        justify-content: center;
        padding: var(--space-4);
        z-index: 100;
      }

      .dialog-panel {
        width: 100%;
        max-width: 440px;
        background-color: var(--color-surface);
        border: 1px solid var(--color-border);
        border-radius: var(--radius-lg);
        box-shadow: var(--shadow-md);
        padding: var(--space-6);
      }

      .dialog-panel__title {
        margin: 0 0 var(--space-2);
        font-size: 1.1rem;
        color: var(--color-primary);
      }

      .dialog-panel__message {
        margin: 0 0 var(--space-5);
        color: var(--color-text-secondary);
        font-size: 0.95rem;
      }

      .dialog-panel__actions {
        display: flex;
        justify-content: flex-end;
        gap: var(--space-3);
      }
    `,
  ],
})
export class ConfirmDialogComponent {
  readonly open = input<boolean>(false);
  readonly title = input<string>('تأكيد الإجراء');
  readonly message = input<string>('');
  readonly confirmLabel = input<string>('تأكيد');
  readonly cancelLabel = input<string>('إلغاء');
  readonly variant = input<'primary' | 'danger'>('primary');
  readonly busy = input<boolean>(false);

  readonly confirmed = output<void>();
  readonly cancelled = output<void>();

  protected onCancel(): void {
    if (!this.busy()) {
      this.cancelled.emit();
    }
  }
}

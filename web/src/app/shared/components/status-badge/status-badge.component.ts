import { Component, computed, input } from '@angular/core';
import { PurchaseRequestStatus } from '../../../features/purchase-requests/models/purchase-request.models';

const STATUS_LABELS: Record<PurchaseRequestStatus, string> = {
  Draft: 'مسودة',
  Submitted: 'مُرسل للاعتماد',
  Approved: 'معتمد',
  Rejected: 'مرفوض',
};

@Component({
  selector: 'app-status-badge',
  standalone: true,
  template: `
    <span class="status-badge" [class]="statusClass()">
      <span class="status-badge__dot" aria-hidden="true"></span>
      {{ label() }}
    </span>
  `,
  styles: [
    `
      .status-badge {
        display: inline-flex;
        align-items: center;
        gap: 0.4rem;
        padding: 0.24rem 0.75rem;
        border-radius: 999px;
        font-size: 0.8rem;
        font-weight: 700;
        white-space: nowrap;
        border: 1px solid transparent;
      }

      .status-badge__dot {
        width: 7px;
        height: 7px;
        border-radius: 50%;
        background-color: currentColor;
        flex-shrink: 0;
      }

      .status-badge--draft {
        background-color: var(--color-draft-bg);
        color: var(--color-draft-text);
        border-color: var(--color-draft-border);
      }

      .status-badge--submitted {
        background-color: var(--color-info-bg);
        color: var(--color-info);
        border-color: var(--color-info-border);
      }

      .status-badge--approved {
        background-color: var(--color-success-bg);
        color: var(--color-success);
        border-color: var(--color-success-border);
      }

      .status-badge--rejected {
        background-color: var(--color-danger-bg);
        color: var(--color-danger);
        border-color: var(--color-danger-border);
      }
    `,
  ],
})
export class StatusBadgeComponent {
  readonly status = input.required<PurchaseRequestStatus>();

  protected readonly label = computed(() => STATUS_LABELS[this.status()]);

  protected readonly statusClass = computed(
    () => `status-badge--${this.status().toLowerCase()}`,
  );
}

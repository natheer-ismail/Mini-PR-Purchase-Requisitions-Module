import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Subject, debounceTime, distinctUntilChanged } from 'rxjs';
import { ApiErrorState } from '../../../../core/models/api-error.model';
import { PagedResponse } from '../../../../core/models/paged-response.model';
import { ApiErrorService } from '../../../../core/services/api-error.service';
import { StatusBadgeComponent } from '../../../../shared/components/status-badge/status-badge.component';
import { DepartmentLookup } from '../../../lookups/models/lookup.models';
import { LookupService } from '../../../lookups/services/lookup.service';
import { PurchaseRequestListItem } from '../../models/purchase-request.models';
import { PurchaseRequestService } from '../../services/purchase-request.service';

/**
 * شاشة اعتماد الطلبات (خاصة بالمدير): تعرض الطلبات المُرسلة (Submitted) وتتيح اعتمادها أو رفضها مباشرة.
 */
@Component({
  selector: 'app-purchase-request-approvals-page',
  standalone: true,
  imports: [RouterLink, DecimalPipe, DatePipe, ReactiveFormsModule, StatusBadgeComponent],
  templateUrl: './purchase-request-approvals.page.html',
  styleUrl: './purchase-request-approvals.page.scss',
})
export class PurchaseRequestApprovalsPage implements OnInit {
  private readonly purchaseRequestService = inject(PurchaseRequestService);
  private readonly lookupService = inject(LookupService);
  private readonly apiErrorService = inject(ApiErrorService);
  private readonly destroyRef = inject(DestroyRef);

  private readonly searchInput$ = new Subject<string>();

  protected readonly departments = signal<DepartmentLookup[]>([]);
  protected readonly response = signal<PagedResponse<PurchaseRequestListItem>>({
    items: [],
    page: 1,
    size: 10,
    totalCount: 0,
    totalPages: 0,
  });

  protected readonly searchTerm = signal('');
  protected readonly selectedDepartmentId = signal<number | null>(null);
  protected readonly currentPage = signal(1);
  protected readonly pageSize = signal(10);

  protected readonly loading = signal(false);
  protected readonly loadFailed = signal(false);
  protected readonly actionInProgressId = signal<number | null>(null);
  protected readonly successMessage = signal<string | null>(null);

  protected readonly pendingRejectItem = signal<PurchaseRequestListItem | null>(null);
  protected readonly rejectError = signal<string | null>(null);
  protected readonly rejectionReasonControl = new FormControl<string>('', { nonNullable: true });

  ngOnInit(): void {
    this.apiErrorService.clear();

    this.searchInput$
      .pipe(
        debounceTime(350),
        distinctUntilChanged(),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((term) => {
        this.searchTerm.set(term);
        this.currentPage.set(1);
        this.loadPendingRequests();
      });

    this.loadDepartments();
    this.loadPendingRequests();
  }

  protected onSearchChange(event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    this.searchInput$.next(value);
  }

  protected onDepartmentChange(event: Event): void {
    const raw = (event.target as HTMLSelectElement).value;
    const parsed = raw ? Number(raw) : null;
    this.selectedDepartmentId.set(parsed !== null && !Number.isNaN(parsed) ? parsed : null);
    this.currentPage.set(1);
    this.loadPendingRequests();
  }

  protected goToPage(page: number): void {
    const totalPages = this.response().totalPages;
    if (page < 1 || (totalPages > 0 && page > totalPages) || page === this.currentPage()) {
      return;
    }

    this.currentPage.set(page);
    this.loadPendingRequests();
  }

  /** اعتماد الطلب المُرسل مباشرة من قائمة الانتظار وتحديث القائمة. */
  protected onApprove(item: PurchaseRequestListItem): void {
    if (this.actionInProgressId() !== null) {
      return;
    }

    this.actionInProgressId.set(item.id);
    this.apiErrorService.clear();
    this.successMessage.set(null);

    this.purchaseRequestService
      .approve(item.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.actionInProgressId.set(null);
          this.successMessage.set(`تم اعتماد طلب الشراء رقم ${item.requestNo} بنجاح.`);
          this.refreshAfterTransition();
        },
        error: () => {
          this.actionInProgressId.set(null);
          this.loadPendingRequests();
        },
      });
  }

  protected openRejectDialog(item: PurchaseRequestListItem): void {
    if (this.actionInProgressId() !== null) {
      return;
    }

    this.pendingRejectItem.set(item);
    this.rejectionReasonControl.setValue('');
    this.rejectError.set(null);
  }

  protected closeRejectDialog(): void {
    if (this.actionInProgressId() === null) {
      this.pendingRejectItem.set(null);
      this.rejectError.set(null);
    }
  }

  /** رفض الطلب مع سبب إلزامي وإزالته من قائمة الانتظار بعد النجاح. */
  protected confirmReject(): void {
    const item = this.pendingRejectItem();
    if (!item || this.actionInProgressId() !== null) {
      return;
    }

    const reason = this.rejectionReasonControl.value.trim();
    if (reason.length === 0) {
      this.rejectError.set('سبب الرفض مطلوب ولا يمكن أن يكون فارغاً.');
      return;
    }

    this.actionInProgressId.set(item.id);
    this.rejectError.set(null);
    this.apiErrorService.clear();
    this.successMessage.set(null);

    this.purchaseRequestService
      .reject(item.id, { note: reason })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.actionInProgressId.set(null);
          this.pendingRejectItem.set(null);
          this.successMessage.set(`تم رفض طلب الشراء رقم ${item.requestNo} وتسجيل سبب الرفض.`);
          this.refreshAfterTransition();
        },
        error: (err: unknown) => {
          this.actionInProgressId.set(null);
          const apiError = err as ApiErrorState | undefined;
          if (apiError?.status === 400) {
            this.rejectError.set(apiError.message);
            return;
          }
          this.pendingRejectItem.set(null);
          this.loadPendingRequests();
        },
      });
  }

  protected dismissSuccess(): void {
    this.successMessage.set(null);
  }

  protected reload(): void {
    this.loadPendingRequests();
  }

  private refreshAfterTransition(): void {
    const remainingOnPage = this.response().items.length - 1;
    if (remainingOnPage <= 0 && this.currentPage() > 1) {
      this.currentPage.update((p) => p - 1);
    }
    this.loadPendingRequests();
  }

  private loadDepartments(): void {
    this.lookupService
      .getDepartments()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (list) => this.departments.set(list),
        error: () => {
          // Handled globally by interceptor
        },
      });
  }

  private loadPendingRequests(): void {
    this.loading.set(true);
    this.loadFailed.set(false);

    this.purchaseRequestService
      .getAll({
        search: this.searchTerm(),
        status: 'Submitted',
        departmentId: this.selectedDepartmentId(),
        page: this.currentPage(),
        size: this.pageSize(),
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (paged) => {
          this.response.set(paged);
          this.loading.set(false);
        },
        error: () => {
          this.loading.set(false);
          this.loadFailed.set(true);
        },
      });
  }
}

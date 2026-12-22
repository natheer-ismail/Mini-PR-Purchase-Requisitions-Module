import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { Subject, debounceTime, distinctUntilChanged } from 'rxjs';
import { PagedResponse } from '../../../../core/models/paged-response.model';
import { ApiErrorService } from '../../../../core/services/api-error.service';
import { ConfirmDialogComponent } from '../../../../shared/components/confirm-dialog/confirm-dialog.component';
import { StatusBadgeComponent } from '../../../../shared/components/status-badge/status-badge.component';
import { DepartmentLookup } from '../../../lookups/models/lookup.models';
import { LookupService } from '../../../lookups/services/lookup.service';
import {
  PurchaseRequestListItem,
  PurchaseRequestStatus,
} from '../../models/purchase-request.models';
import { PurchaseRequestService } from '../../services/purchase-request.service';

/**
 * صفحة قائمة طلبات الشراء: تدير البحث المؤجل (debounce)، التصفية، الترقيم الخادمي، وحذف المسودات.
 */
@Component({
  selector: 'app-purchase-request-list-page',
  standalone: true,
  imports: [RouterLink, DecimalPipe, DatePipe, StatusBadgeComponent, ConfirmDialogComponent],
  templateUrl: './purchase-request-list.page.html',
  styleUrl: './purchase-request-list.page.scss',
})
export class PurchaseRequestListPage implements OnInit {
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
  protected readonly selectedStatus = signal<PurchaseRequestStatus | ''>('');
  protected readonly selectedDepartmentId = signal<number | null>(null);
  protected readonly currentPage = signal(1);
  protected readonly pageSize = signal(10);

  protected readonly loading = signal(false);
  protected readonly loadFailed = signal(false);
  protected readonly deleting = signal(false);
  protected readonly pendingDeleteItem = signal<PurchaseRequestListItem | null>(null);
  protected readonly successMessage = signal<string | null>(null);

  protected readonly hasActiveFilters = computed(
    () =>
      this.searchTerm().trim().length > 0 ||
      this.selectedStatus() !== '' ||
      this.selectedDepartmentId() !== null,
  );

  protected readonly deleteDialogMessage = computed(() => {
    const item = this.pendingDeleteItem();
    return item
      ? `هل أنت متأكد من حذف طلب الشراء رقم ${item.requestNo}؟ لا يمكن التراجع عن هذا الإجراء.`
      : '';
  });

  ngOnInit(): void {
    this.apiErrorService.clear();

    // عرض رسالة النجاح القادمة من شاشة التفاصيل بعد إرسال طلب للاعتماد
    const navState = globalThis.history?.state as { successMessage?: string } | undefined;
    if (navState?.successMessage) {
      this.successMessage.set(navState.successMessage);
    }

    // تأخير طلب البحث 350ms وإعادة الترقيم إلى الصفحة الأولى عند تغيّر النص
    this.searchInput$
      .pipe(
        debounceTime(350),
        distinctUntilChanged(),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((term) => {
        this.searchTerm.set(term);
        this.currentPage.set(1);
        this.loadRequests();
      });

    this.loadDepartments();
    this.loadRequests();
  }

  protected onSearchChange(event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    // تأخير طلب البحث 350ms وإعادة الترقيم إلى الصفحة الأولى عند تغيّر النص
    this.searchInput$.next(value);
  }

  protected onStatusChange(event: Event): void {
    const value = (event.target as HTMLSelectElement).value as PurchaseRequestStatus | '';
    this.selectedStatus.set(value);
    this.currentPage.set(1);
    this.loadRequests();
  }

  protected onDepartmentChange(event: Event): void {
    const raw = (event.target as HTMLSelectElement).value;
    const parsed = raw ? Number(raw) : null;
    this.selectedDepartmentId.set(parsed !== null && !Number.isNaN(parsed) ? parsed : null);
    this.currentPage.set(1);
    this.loadRequests();
  }

  protected onPageSizeChange(event: Event): void {
    const parsed = Number((event.target as HTMLSelectElement).value);
    if (!Number.isNaN(parsed) && parsed > 0) {
      this.pageSize.set(parsed);
      this.currentPage.set(1);
      this.loadRequests();
    }
  }

  protected goToPage(page: number): void {
    const totalPages = this.response().totalPages;
    if (page < 1 || (totalPages > 0 && page > totalPages) || page === this.currentPage()) {
      return;
    }

    this.currentPage.set(page);
    this.loadRequests();
  }

  protected resetFilters(): void {
    this.searchTerm.set('');
    this.selectedStatus.set('');
    this.selectedDepartmentId.set(null);
    this.currentPage.set(1);
    this.loadRequests();
  }

  protected requestDelete(item: PurchaseRequestListItem): void {
    if (item.status !== 'Draft' || this.deleting()) {
      return;
    }
    this.pendingDeleteItem.set(item);
  }

  protected cancelDelete(): void {
    this.pendingDeleteItem.set(null);
  }

  /** تنفيذ حذف طلب المسودة بعد تأكيد المستخدم وتحديث القائمة والصفحة الحالية. */
  protected confirmDelete(): void {
    const target = this.pendingDeleteItem();
    if (!target || this.deleting()) {
      return;
    }

    this.deleting.set(true);
    this.apiErrorService.clear();
    this.successMessage.set(null);

    this.purchaseRequestService
      .delete(target.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.deleting.set(false);
          this.pendingDeleteItem.set(null);
          this.successMessage.set(`تم حذف طلب الشراء رقم ${target.requestNo} بنجاح.`);

          const remainingOnPage = this.response().items.length - 1;
          if (remainingOnPage <= 0 && this.currentPage() > 1) {
            this.currentPage.update((p) => p - 1);
          }

          this.loadRequests();
        },
        error: () => {
          this.deleting.set(false);
          this.pendingDeleteItem.set(null);
        },
      });
  }

  protected dismissSuccess(): void {
    this.successMessage.set(null);
  }

  protected reload(): void {
    this.loadRequests();
  }

  private loadDepartments(): void {
    this.lookupService
      .getDepartments()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (list) => this.departments.set(list),
        error: () => {
          // Handled globally by httpErrorInterceptor
        },
      });
  }

  private loadRequests(): void {
    this.loading.set(true);
    this.loadFailed.set(false);

    this.purchaseRequestService
      .getAll({
        search: this.searchTerm(),
        status: this.selectedStatus(),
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

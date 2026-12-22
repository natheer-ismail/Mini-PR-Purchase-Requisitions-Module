import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ApiErrorState } from '../../../../core/models/api-error.model';
import { ApiErrorService } from '../../../../core/services/api-error.service';
import { ConfirmDialogComponent } from '../../../../shared/components/confirm-dialog/confirm-dialog.component';
import { StatusBadgeComponent } from '../../../../shared/components/status-badge/status-badge.component';
import { PurchaseRequestDetails } from '../../models/purchase-request.models';
import { PurchaseRequestService } from '../../services/purchase-request.service';

/**
 * صفحة تفاصيل طلب الشراء وتنفيذ انتقالات دورة الاعتماد (إرسال، اعتماد، رفض، وحذف المسودة).
 */
@Component({
  selector: 'app-purchase-request-details-page',
  standalone: true,
  imports: [
    RouterLink,
    DatePipe,
    DecimalPipe,
    ReactiveFormsModule,
    StatusBadgeComponent,
    ConfirmDialogComponent,
  ],
  templateUrl: './purchase-request-details.page.html',
  styleUrl: './purchase-request-details.page.scss',
})
export class PurchaseRequestDetailsPage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly purchaseRequestService = inject(PurchaseRequestService);
  private readonly apiErrorService = inject(ApiErrorService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly request = signal<PurchaseRequestDetails | null>(null);
  protected readonly loading = signal(false);
  protected readonly notFound = signal(false);
  protected readonly loadFailed = signal(false);
  protected readonly actionInProgress = signal(false);
  protected readonly successMessage = signal<string | null>(null);

  protected readonly deleteDialogOpen = signal(false);
  protected readonly rejectDialogOpen = signal(false);
  protected readonly rejectError = signal<string | null>(null);

  protected readonly rejectionReasonControl = new FormControl<string>('', { nonNullable: true });

  protected readonly deleteMessage = computed(() => {
    const pr = this.request();
    return pr
      ? `هل أنت متأكد من حذف طلب الشراء رقم ${pr.requestNo}؟ لا يمكن التراجع عن هذا الإجراء.`
      : '';
  });

  private requestId: number | null = null;

  ngOnInit(): void {
    this.apiErrorService.clear();

    const idParam = this.route.snapshot.paramMap.get('id');
    const parsed = idParam ? Number(idParam) : NaN;
    if (!Number.isInteger(parsed) || parsed <= 0) {
      this.notFound.set(true);
      return;
    }

    this.requestId = parsed;
    this.loadDetails(parsed);
  }

  protected reload(): void {
    if (this.requestId !== null) {
      this.loadDetails(this.requestId);
    }
  }

  protected dismissSuccess(): void {
    this.successMessage.set(null);
  }

  protected onSubmitForApproval(): void {
    const pr = this.request();
    if (!pr || pr.status !== 'Draft' || this.actionInProgress()) {
      return;
    }

    this.actionInProgress.set(true);
    this.apiErrorService.clear();
    this.successMessage.set(null);

    this.purchaseRequestService
      .submit(pr.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.actionInProgress.set(false);
          void this.router.navigate(['/purchase-requests'], {
            state: {
              successMessage: `تم إرسال طلب الشراء رقم ${pr.requestNo} للاعتماد بنجاح.`,
            },
          });
        },
        error: (err: unknown) => this.handleWorkflowError(err, pr.id),
      });
  }

  protected onApprove(): void {
    const pr = this.request();
    if (!pr || pr.status !== 'Submitted' || this.actionInProgress()) {
      return;
    }

    this.actionInProgress.set(true);
    this.apiErrorService.clear();
    this.successMessage.set(null);

    this.purchaseRequestService
      .approve(pr.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.actionInProgress.set(false);
          this.successMessage.set('تم اعتماد طلب الشراء بنجاح.');
          this.loadDetails(pr.id);
        },
        error: (err: unknown) => this.handleWorkflowError(err, pr.id),
      });
  }

  protected openRejectDialog(): void {
    const pr = this.request();
    if (!pr || pr.status !== 'Submitted' || this.actionInProgress()) {
      return;
    }

    this.rejectionReasonControl.setValue('');
    this.rejectError.set(null);
    this.rejectDialogOpen.set(true);
  }

  protected closeRejectDialog(): void {
    if (!this.actionInProgress()) {
      this.rejectDialogOpen.set(false);
      this.rejectError.set(null);
    }
  }

  /** تأكيد رفض الطلب بعد التحقق من إدخال سبب غير فارغ ثم إعادة تحميل أحدث حالة من الخادم. */
  protected confirmReject(): void {
    const pr = this.request();
    if (!pr || pr.status !== 'Submitted' || this.actionInProgress()) {
      return;
    }

    const reason = this.rejectionReasonControl.value.trim();
    if (reason.length === 0) {
      this.rejectError.set('سبب الرفض مطلوب ولا يمكن أن يكون فارغاً.');
      return;
    }

    this.actionInProgress.set(true);
    this.rejectError.set(null);
    this.apiErrorService.clear();
    this.successMessage.set(null);

    this.purchaseRequestService
      .reject(pr.id, { note: reason })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.actionInProgress.set(false);
          this.rejectDialogOpen.set(false);
          this.successMessage.set('تم رفض طلب الشراء وتسجيل سبب الرفض.');
          this.loadDetails(pr.id);
        },
        error: (err: unknown) => {
          this.actionInProgress.set(false);
          const apiError = err as ApiErrorState | undefined;
          if (apiError?.status === 400) {
            this.rejectError.set(apiError.message);
            return;
          }
          this.rejectDialogOpen.set(false);
          if (apiError?.status === 409) {
            this.loadDetails(pr.id);
          } else if (apiError?.status === 404) {
            this.notFound.set(true);
          }
        },
      });
  }

  protected openDeleteDialog(): void {
    const pr = this.request();
    if (!pr || pr.status !== 'Draft' || this.actionInProgress()) {
      return;
    }
    this.deleteDialogOpen.set(true);
  }

  protected closeDeleteDialog(): void {
    if (!this.actionInProgress()) {
      this.deleteDialogOpen.set(false);
    }
  }

  protected confirmDelete(): void {
    const pr = this.request();
    if (!pr || pr.status !== 'Draft' || this.actionInProgress()) {
      return;
    }

    this.actionInProgress.set(true);
    this.apiErrorService.clear();

    this.purchaseRequestService
      .delete(pr.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.actionInProgress.set(false);
          this.deleteDialogOpen.set(false);
          void this.router.navigate(['/purchase-requests']);
        },
        error: (err: unknown) => {
          this.deleteDialogOpen.set(false);
          this.handleWorkflowError(err, pr.id);
        },
      });
  }

  /** معالجة أخطاء انتقالات الحالة؛ عند حدوث تعارض 409 يتم تحديث البيانات بأحدث حالة من الخادم. */
  private handleWorkflowError(err: unknown, id: number): void {
    this.actionInProgress.set(false);
    const apiError = err as ApiErrorState | undefined;
    if (apiError?.status === 409) {
      // Refresh server state when a concurrent or invalid transition occurs.
      this.loadDetails(id);
    } else if (apiError?.status === 404) {
      this.notFound.set(true);
    }
  }

  private loadDetails(id: number): void {
    this.loading.set(true);
    this.loadFailed.set(false);
    this.notFound.set(false);

    this.purchaseRequestService
      .getById(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (details) => {
          this.request.set(details);
          this.loading.set(false);
        },
        error: (err: unknown) => {
          this.loading.set(false);
          const apiError = err as ApiErrorState | undefined;
          if (apiError?.status === 404) {
            this.notFound.set(true);
          } else {
            this.loadFailed.set(true);
          }
        },
      });
  }
}

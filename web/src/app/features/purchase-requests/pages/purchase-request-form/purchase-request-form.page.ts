import { DecimalPipe } from '@angular/common';
import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  AbstractControl,
  FormArray,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Subject, debounceTime, distinctUntilChanged, switchMap } from 'rxjs';
import { ApiErrorState } from '../../../../core/models/api-error.model';
import { ApiErrorService } from '../../../../core/services/api-error.service';
import { DepartmentLookup, ItemLookup } from '../../../lookups/models/lookup.models';
import { LookupService } from '../../../lookups/services/lookup.service';
import {
  CreatePurchaseRequestRequest,
  PurchaseRequestDetails,
  PurchaseRequestLineInput,
  UpdatePurchaseRequestRequest,
} from '../../models/purchase-request.models';
import { PurchaseRequestService } from '../../services/purchase-request.service';

interface PurchaseRequestLineForm {
  itemId: FormControl<number | null>;
  quantity: FormControl<number | null>;
  unitPrice: FormControl<number | null>;
}

interface PurchaseRequestForm {
  departmentId: FormControl<number | null>;
  requestedBy: FormControl<string>;
  note: FormControl<string>;
  lines: FormArray<FormGroup<PurchaseRequestLineForm>>;
}

function nonBlankValidator(control: AbstractControl<string>): ValidationErrors | null {
  const value = control.value;
  return typeof value === 'string' && value.trim().length > 0 ? null : { required: true };
}

function positiveNumberValidator(control: AbstractControl<number | null>): ValidationErrors | null {
  const value = control.value;
  if (value === null || value === undefined || Number.isNaN(value)) {
    return { required: true };
  }
  return value > 0 ? null : { positive: true };
}

function roundCurrency(value: number): number {
  return Math.round((value + Number.EPSILON) * 100) / 100;
}

/**
 * صفحة إنشاء وتعديل طلب الشراء باستخدام Reactive Forms و FormArray مع معاينة فورية للإجماليات.
 */
@Component({
  selector: 'app-purchase-request-form-page',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, DecimalPipe],
  templateUrl: './purchase-request-form.page.html',
  styleUrl: './purchase-request-form.page.scss',
})
export class PurchaseRequestFormPage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly purchaseRequestService = inject(PurchaseRequestService);
  private readonly lookupService = inject(LookupService);
  private readonly apiErrorService = inject(ApiErrorService);
  private readonly destroyRef = inject(DestroyRef);

  private readonly itemSearch$ = new Subject<string>();

  protected readonly editId = signal<number | null>(null);
  protected readonly isEditMode = computed(() => this.editId() !== null);
  protected readonly editingRequestNo = signal<string | null>(null);

  protected readonly departments = signal<DepartmentLookup[]>([]);
  protected readonly searchedItems = signal<ItemLookup[]>([]);
  private readonly cachedItemsById = signal<Map<number, ItemLookup>>(new Map());

  protected readonly itemSearchTerm = signal('');
  protected readonly searchingItems = signal(false);

  protected readonly loading = signal(false);
  protected readonly saving = signal(false);
  protected readonly nonDraftBlocked = signal(false);
  protected readonly notFound = signal(false);
  protected readonly serverFieldErrors = signal<string[]>([]);

  protected readonly form = new FormGroup<PurchaseRequestForm>({
    departmentId: new FormControl<number | null>(null, [Validators.required]),
    requestedBy: new FormControl<string>('', {
      nonNullable: true,
      validators: [nonBlankValidator, Validators.maxLength(100)],
    }),
    note: new FormControl<string>('', { nonNullable: true }),
    lines: new FormArray<FormGroup<PurchaseRequestLineForm>>([], [Validators.minLength(1)]),
  });

  protected readonly availableItems = computed<ItemLookup[]>(() => {
    const merged = new Map<number, ItemLookup>();
    for (const item of this.searchedItems()) {
      merged.set(item.id, item);
    }
    // Preserve any already-selected items even if current item search filter narrows results.
    for (const group of this.linesArray.controls) {
      const id = group.controls.itemId.value;
      if (id !== null && !merged.has(id)) {
        const cached = this.cachedItemsById().get(id);
        if (cached) {
          merged.set(id, cached);
        }
      }
    }
    return Array.from(merged.values());
  });

  protected get linesArray(): FormArray<FormGroup<PurchaseRequestLineForm>> {
    return this.form.controls.lines;
  }

  ngOnInit(): void {
    this.apiErrorService.clear();

    const idParam = this.route.snapshot.paramMap.get('id');
    if (idParam !== null) {
      const parsedId = Number(idParam);
      if (Number.isInteger(parsedId) && parsedId > 0) {
        this.editId.set(parsedId);
      } else {
        this.notFound.set(true);
        return;
      }
    }

    this.setupItemSearch();
    this.loadLookups();

    const id = this.editId();
    if (id !== null) {
      this.loadRequestForEdit(id);
    } else {
      this.addLine();
    }
  }

  protected addLine(itemId: number | null = null, quantity: number | null = 1, unitPrice: number | null = null): void {
    const lineGroup = new FormGroup<PurchaseRequestLineForm>({
      itemId: new FormControl<number | null>(itemId, [Validators.required]),
      quantity: new FormControl<number | null>(quantity, [positiveNumberValidator]),
      unitPrice: new FormControl<number | null>(unitPrice, [positiveNumberValidator]),
    });

    this.linesArray.push(lineGroup);
  }

  protected removeLine(index: number): void {
    if (this.linesArray.length <= 1) {
      return;
    }
    this.linesArray.removeAt(index);
  }

  protected onItemSelected(index: number): void {
    const lineGroup = this.linesArray.at(index);
    const selectedId = lineGroup.controls.itemId.value;
    if (selectedId === null) {
      return;
    }

    const item = this.availableItems().find((i) => i.id === selectedId);
    if (item) {
      this.cacheItem(item);
      lineGroup.controls.unitPrice.setValue(item.estimatedPrice);
      lineGroup.controls.unitPrice.markAsDirty();
    }
  }

  protected onItemSearchInput(event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    this.itemSearchTerm.set(value);
    this.itemSearch$.next(value);
  }

  protected getLinePreviewTotal(index: number): number {
    const line = this.linesArray.at(index);
    const qty = line.controls.quantity.value ?? 0;
    const price = line.controls.unitPrice.value ?? 0;
    if (qty <= 0 || price <= 0) {
      return 0;
    }
    return roundCurrency(qty * price);
  }

  protected getOverallPreviewTotal(): number {
    let sum = 0;
    for (let i = 0; i < this.linesArray.length; i++) {
      sum += this.getLinePreviewTotal(i);
    }
    return roundCurrency(sum);
  }

  protected hasControlError(control: AbstractControl, errorCode?: string): boolean {
    if (!control.invalid || (!control.touched && !control.dirty)) {
      return false;
    }
    return errorCode ? control.hasError(errorCode) : true;
  }

  /**
   * إرسال بيانات الطلب فقط (بدون الإجماليات) للخادم الذي يتولى الحساب والاعتماد النهائي.
   */
  protected onSubmit(): void {
    if (this.saving() || this.nonDraftBlocked()) {
      return;
    }

    this.apiErrorService.clear();
    this.serverFieldErrors.set([]);

    if (this.form.invalid || this.linesArray.length === 0) {
      this.form.markAllAsTouched();
      return;
    }

    const departmentId = this.form.controls.departmentId.value;
    if (departmentId === null) {
      this.form.controls.departmentId.markAsTouched();
      return;
    }

    const lines: PurchaseRequestLineInput[] = this.linesArray.controls.map((lineGroup) => ({
      itemId: Number(lineGroup.controls.itemId.value),
      quantity: Number(lineGroup.controls.quantity.value),
      unitPrice: Number(lineGroup.controls.unitPrice.value),
    }));

    const trimmedNote = this.form.controls.note.value.trim();
    const payload: CreatePurchaseRequestRequest | UpdatePurchaseRequestRequest = {
      departmentId: Number(departmentId),
      requestedBy: this.form.controls.requestedBy.value.trim(),
      note: trimmedNote.length > 0 ? trimmedNote : null,
      lines,
    };

    this.saving.set(true);

    const id = this.editId();
    const request$ =
      id !== null
        ? this.purchaseRequestService.update(id, payload)
        : this.purchaseRequestService.create(payload);

    request$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (saved) => {
        this.saving.set(false);
        void this.router.navigate(['/purchase-requests', saved.id]);
      },
      error: (err: unknown) => {
        this.saving.set(false);
        const apiError = err as ApiErrorState | undefined;
        if (apiError?.fieldErrors) {
          const messages = Object.values(apiError.fieldErrors).flat();
          this.serverFieldErrors.set(messages);
        }
      },
    });
  }

  private setupItemSearch(): void {
    this.itemSearch$
      .pipe(
        debounceTime(300),
        distinctUntilChanged(),
        switchMap((term) => {
          this.searchingItems.set(true);
          return this.lookupService.getItems(term);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (items) => {
          this.searchingItems.set(false);
          this.searchedItems.set(items);
          this.cacheItems(items);
        },
        error: () => {
          this.searchingItems.set(false);
        },
      });
  }

  private loadLookups(): void {
    this.lookupService
      .getDepartments()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (depts) => this.departments.set(depts),
        error: () => {
          // Handled globally by interceptor
        },
      });

    this.searchingItems.set(true);
    this.lookupService
      .getItems()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (items) => {
          this.searchingItems.set(false);
          this.searchedItems.set(items);
          this.cacheItems(items);
        },
        error: () => {
          this.searchingItems.set(false);
        },
      });
  }

  private loadRequestForEdit(id: number): void {
    this.loading.set(true);

    this.purchaseRequestService
      .getById(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (details) => {
          this.loading.set(false);
          this.populateFromDetails(details);
        },
        error: (err: unknown) => {
          this.loading.set(false);
          const apiError = err as ApiErrorState | undefined;
          if (apiError?.status === 404) {
            this.notFound.set(true);
          }
        },
      });
  }

  /** تعبئة النموذج في وضع التعديل ومنع التعديل إذا لم تكن حالة الطلب مسودة. */
  private populateFromDetails(details: PurchaseRequestDetails): void {
    this.editingRequestNo.set(details.requestNo);

    if (details.status !== 'Draft') {
      this.nonDraftBlocked.set(true);
      return;
    }

    this.form.controls.departmentId.setValue(details.departmentId);
    this.form.controls.requestedBy.setValue(details.requestedBy);
    this.form.controls.note.setValue(details.note ?? '');

    this.linesArray.clear();
    for (const line of details.lines) {
      this.cacheItem({
        id: line.itemId,
        code: line.itemCode,
        name: line.itemName,
        unit: line.unit,
        estimatedPrice: line.unitPrice,
      });
      this.addLine(line.itemId, line.quantity, line.unitPrice);
    }

    if (this.linesArray.length === 0) {
      this.addLine();
    }
  }

  private cacheItem(item: ItemLookup): void {
    const next = new Map(this.cachedItemsById());
    next.set(item.id, item);
    this.cachedItemsById.set(next);
  }

  private cacheItems(items: ItemLookup[]): void {
    const next = new Map(this.cachedItemsById());
    for (const item of items) {
      next.set(item.id, item);
    }
    this.cachedItemsById.set(next);
  }
}

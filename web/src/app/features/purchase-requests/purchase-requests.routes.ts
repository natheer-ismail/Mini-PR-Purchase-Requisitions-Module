import { Routes } from '@angular/router';

export const PURCHASE_REQUEST_ROUTES: Routes = [
  {
    path: '',
    loadComponent: () =>
      import('./pages/purchase-request-list/purchase-request-list.page').then(
        (m) => m.PurchaseRequestListPage,
      ),
    title: 'قائمة طلبات الشراء',
  },
  {
    path: 'new',
    loadComponent: () =>
      import('./pages/purchase-request-form/purchase-request-form.page').then(
        (m) => m.PurchaseRequestFormPage,
      ),
    title: 'إنشاء طلب شراء جديد',
  },
  {
    path: ':id',
    loadComponent: () =>
      import('./pages/purchase-request-details/purchase-request-details.page').then(
        (m) => m.PurchaseRequestDetailsPage,
      ),
    title: 'تفاصيل طلب الشراء',
  },
  {
    path: ':id/edit',
    loadComponent: () =>
      import('./pages/purchase-request-form/purchase-request-form.page').then(
        (m) => m.PurchaseRequestFormPage,
      ),
    title: 'تعديل طلب الشراء',
  },
];

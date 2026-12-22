import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { ApiErrorState, ValidationProblemDetails } from '../models/api-error.model';
import { ApiErrorService } from '../services/api-error.service';

const GENERIC_SERVER_ERROR_MESSAGE = 'حدث خطأ غير متوقع في الخادم. يرجى المحاولة لاحقاً.';
const NETWORK_ERROR_MESSAGE = 'تعذر الاتصال بالخادم. يرجى التحقق من تشغيل الخدمة واتصال الشبكة.';

function isValidationProblemDetails(payload: unknown): payload is ValidationProblemDetails {
  return typeof payload === 'object' && payload !== null;
}

function normalizeHttpError(error: HttpErrorResponse): ApiErrorState {
  if (error.status === 0) {
    return {
      status: 0,
      title: 'خطأ في الاتصال',
      message: NETWORK_ERROR_MESSAGE,
      fieldErrors: {},
    };
  }

  // Never expose internal server error details or stack traces to end users.
  if (error.status >= 500) {
    return {
      status: error.status,
      title: 'خطأ في الخادم',
      message: GENERIC_SERVER_ERROR_MESSAGE,
      fieldErrors: {},
    };
  }

  if (isValidationProblemDetails(error.error)) {
    const problem = error.error;
    const fieldErrors = problem.errors ?? {};
    const firstValidationMessage = Object.values(fieldErrors).flat()[0];

    return {
      status: problem.status ?? error.status,
      title: problem.title ?? 'تعذر تنفيذ الطلب',
      message: firstValidationMessage ?? problem.detail ?? problem.title ?? 'حدث خطأ في البيانات المرسلة.',
      fieldErrors,
    };
  }

  return {
    status: error.status,
    title: 'تعذر تنفيذ الطلب',
    message: 'حدث خطأ أثناء معالجة الطلب. يرجى التحقق من البيانات والمحاولة مجدداً.',
    fieldErrors: {},
  };
}

/**
 * معترض HTTP عام يوحّد رسائل أخطاء الـ API (ProblemDetails و ValidationProblemDetails)
 * ويخفي تفاصيل أخطاء الخادم الداخلية (5xx) قبل عرضها للمستخدم.
 */
export const httpErrorInterceptor: HttpInterceptorFn = (req, next) => {
  const apiErrorService = inject(ApiErrorService);

  return next(req).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse) {
        const normalized = normalizeHttpError(error);
        apiErrorService.setError(normalized);
        return throwError(() => normalized);
      }

      return throwError(() => error);
    }),
  );
};

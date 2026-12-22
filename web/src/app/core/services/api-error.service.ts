import { Injectable, signal } from '@angular/core';
import { ApiErrorState } from '../models/api-error.model';

/**
 * Signal-backed store exposing normalized API errors to the application shell and pages.
 */
@Injectable({ providedIn: 'root' })
export class ApiErrorService {
  private readonly errorSignal = signal<ApiErrorState | null>(null);

  readonly currentError = this.errorSignal.asReadonly();

  setError(error: ApiErrorState): void {
    this.errorSignal.set(error);
  }

  clear(): void {
    this.errorSignal.set(null);
  }
}

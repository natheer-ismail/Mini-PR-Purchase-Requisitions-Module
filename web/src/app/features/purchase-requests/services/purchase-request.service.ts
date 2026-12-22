import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { PagedResponse } from '../../../core/models/paged-response.model';
import {
  CreatePurchaseRequestRequest,
  PurchaseRequestDetails,
  PurchaseRequestListItem,
  PurchaseRequestQueryParams,
  RejectPurchaseRequestRequest,
  UpdatePurchaseRequestRequest,
} from '../models/purchase-request.models';

@Injectable({ providedIn: 'root' })
export class PurchaseRequestService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/purchase-requests`;

  getAll(query?: PurchaseRequestQueryParams): Observable<PagedResponse<PurchaseRequestListItem>> {
    let params = new HttpParams();

    if (query?.search?.trim()) {
      params = params.set('search', query.search.trim());
    }
    if (query?.status) {
      params = params.set('status', query.status);
    }
    if (query?.departmentId !== undefined && query?.departmentId !== null) {
      params = params.set('departmentId', String(query.departmentId));
    }
    if (query?.page !== undefined) {
      params = params.set('page', String(query.page));
    }
    if (query?.size !== undefined) {
      params = params.set('size', String(query.size));
    }

    return this.http.get<PagedResponse<PurchaseRequestListItem>>(this.baseUrl, { params });
  }

  getById(id: number): Observable<PurchaseRequestDetails> {
    return this.http.get<PurchaseRequestDetails>(`${this.baseUrl}/${id}`);
  }

  create(payload: CreatePurchaseRequestRequest): Observable<PurchaseRequestDetails> {
    return this.http.post<PurchaseRequestDetails>(this.baseUrl, payload);
  }

  update(id: number, payload: UpdatePurchaseRequestRequest): Observable<PurchaseRequestDetails> {
    return this.http.put<PurchaseRequestDetails>(`${this.baseUrl}/${id}`, payload);
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }

  submit(id: number): Observable<PurchaseRequestDetails> {
    return this.http.post<PurchaseRequestDetails>(`${this.baseUrl}/${id}/submit`, {});
  }

  approve(id: number): Observable<PurchaseRequestDetails> {
    return this.http.post<PurchaseRequestDetails>(`${this.baseUrl}/${id}/approve`, {});
  }

  reject(id: number, payload: RejectPurchaseRequestRequest): Observable<PurchaseRequestDetails> {
    return this.http.post<PurchaseRequestDetails>(`${this.baseUrl}/${id}/reject`, payload);
  }
}

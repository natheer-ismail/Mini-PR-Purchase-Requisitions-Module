import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { DepartmentLookup, ItemLookup } from '../models/lookup.models';

/**
 * خدمة جلب القوائم المرجعية للأقسام والأصناف (مع البحث الخادمي في الأصناف).
 */
@Injectable({ providedIn: 'root' })
export class LookupService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/lookups`;

  getDepartments(): Observable<DepartmentLookup[]> {
    return this.http.get<DepartmentLookup[]>(`${this.baseUrl}/departments`);
  }

  getItems(search?: string): Observable<ItemLookup[]> {
    let params = new HttpParams();
    const trimmed = search?.trim();
    if (trimmed) {
      params = params.set('search', trimmed);
    }

    return this.http.get<ItemLookup[]>(`${this.baseUrl}/items`, { params });
  }
}

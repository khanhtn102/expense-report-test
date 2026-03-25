import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  ExpenseReportSummaryDto,
  ExpenseReportDto,
  CreateExpenseReportRequest,
  UpdateExpenseReportRequest,
} from '../models/expense-report.models';

@Injectable({ providedIn: 'root' })
export class ExpenseReportService {
  private baseUrl = `${environment.apiUrl}/expense-reports`;

  constructor(private http: HttpClient) {}

  list(status?: string): Observable<ExpenseReportSummaryDto[]> {
    let params = new HttpParams();
    if (status) {
      params = params.set('status', status);
    }
    return this.http.get<ExpenseReportSummaryDto[]>(this.baseUrl, { params });
  }

  getById(id: string): Observable<ExpenseReportDto> {
    return this.http.get<ExpenseReportDto>(`${this.baseUrl}/${id}`);
  }

  create(request: CreateExpenseReportRequest): Observable<{ id: string }> {
    return this.http.post<{ id: string }>(this.baseUrl, request);
  }

  update(id: string, request: UpdateExpenseReportRequest): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${id}`, request);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }

  submit(id: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${id}/submit`, {});
  }

  reset(id: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${id}/reset`, {});
  }
}

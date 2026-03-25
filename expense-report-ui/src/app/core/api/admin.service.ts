import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ExpenseReportSummaryDto, ExpenseReportDto } from '../models/expense-report.models';

@Injectable({ providedIn: 'root' })
export class AdminService {
  private baseUrl = `${environment.apiUrl}/admin/expense-reports`;

  constructor(private http: HttpClient) {}

  listAll(status?: string): Observable<ExpenseReportSummaryDto[]> {
    let params = new HttpParams();
    if (status) {
      params = params.set('status', status);
    }
    return this.http.get<ExpenseReportSummaryDto[]>(this.baseUrl, { params });
  }

  getById(id: string): Observable<ExpenseReportDto> {
    return this.http.get<ExpenseReportDto>(`${this.baseUrl}/${id}`);
  }

  approve(id: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${id}/approve`, {});
  }

  reject(id: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${id}/reject`, {});
  }
}

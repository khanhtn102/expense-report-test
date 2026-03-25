import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AddExpenseItemRequest, UpdateExpenseItemRequest } from '../models/expense-report.models';

@Injectable({ providedIn: 'root' })
export class ExpenseItemService {
  constructor(private http: HttpClient) {}

  add(reportId: string, request: AddExpenseItemRequest): Observable<void> {
    return this.http.post<void>(`${environment.apiUrl}/expense-reports/${reportId}/items`, request);
  }

  update(reportId: string, itemId: string, request: UpdateExpenseItemRequest): Observable<void> {
    return this.http.put<void>(
      `${environment.apiUrl}/expense-reports/${reportId}/items/${itemId}`,
      request
    );
  }

  delete(reportId: string, itemId: string): Observable<void> {
    return this.http.delete<void>(
      `${environment.apiUrl}/expense-reports/${reportId}/items/${itemId}`
    );
  }
}

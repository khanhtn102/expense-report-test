export enum ReportStatus {
  Draft = 'Draft',
  Submitted = 'Submitted',
  Approved = 'Approved',
  Rejected = 'Rejected',
}

export interface ExpenseReportSummaryDto {
  id: string;
  userId: string;
  title: string;
  status: ReportStatus;
  totalAmount: number;
}

export interface ExpenseReportDto {
  id: string;
  userId: string;
  title: string;
  description: string | null;
  status: ReportStatus;
  totalAmount: number;
  items: ExpenseItemDto[];
}

export interface ExpenseItemDto {
  id: string;
  amount: number;
  currency: string;
  category: string;
  merchantName: string;
  transactionDate: string;
}

export interface CreateExpenseReportRequest {
  title: string;
  description?: string;
}

export interface UpdateExpenseReportRequest {
  title: string;
  description?: string;
}

export interface AddExpenseItemRequest {
  amount: number;
  currency: string;
  category: string;
  merchantName: string;
  transactionDate: string;
}

export interface UpdateExpenseItemRequest {
  amount: number;
  currency: string;
  category: string;
  merchantName: string;
  transactionDate: string;
}

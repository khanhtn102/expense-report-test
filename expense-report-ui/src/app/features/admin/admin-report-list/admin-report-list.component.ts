import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { MatTableModule } from '@angular/material/table';
import { MatSelectModule } from '@angular/material/select';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatChipsModule } from '@angular/material/chips';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { AdminService } from '../../../core/api/admin.service';
import { ExpenseReportSummaryDto, ReportStatus } from '../../../core/models/expense-report.models';

@Component({
  selector: 'app-admin-report-list',
  standalone: true,
  imports: [
    CommonModule,
    MatTableModule,
    MatSelectModule,
    MatFormFieldModule,
    MatChipsModule,
    MatProgressSpinnerModule,
  ],
  templateUrl: './admin-report-list.component.html',
  styleUrl: './admin-report-list.component.scss',
})
export class AdminReportListComponent implements OnInit {
  reports: ExpenseReportSummaryDto[] = [];
  displayedColumns = ['title', 'userId', 'status', 'totalAmount'];
  statusFilter = 'Submitted';
  statuses = ['', 'Draft', 'Submitted', 'Approved', 'Rejected'];
  loading = false;

  constructor(
    private adminService: AdminService,
    private router: Router
  ) {}

  ngOnInit(): void {
    this.loadReports();
  }

  loadReports(): void {
    this.loading = true;
    this.adminService.listAll(this.statusFilter || undefined).subscribe({
      next: (data) => {
        this.reports = data;
        this.loading = false;
      },
      error: () => (this.loading = false),
    });
  }

  onFilterChange(status: string): void {
    this.statusFilter = status;
    this.loadReports();
  }

  onRowClick(report: ExpenseReportSummaryDto): void {
    this.router.navigate(['/admin/reports', report.id]);
  }

  getStatusColor(status: ReportStatus): string {
    const colors: Record<string, string> = {
      Draft: '',
      Submitted: 'primary',
      Approved: 'accent',
      Rejected: 'warn',
    };
    return colors[status] || '';
  }
}

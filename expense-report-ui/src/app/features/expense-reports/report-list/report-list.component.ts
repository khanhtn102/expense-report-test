import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { MatTableModule } from '@angular/material/table';
import { MatSelectModule } from '@angular/material/select';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatChipsModule } from '@angular/material/chips';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { ExpenseReportService } from '../../../core/api/expense-report.service';
import { ExpenseReportSummaryDto, ReportStatus } from '../../../core/models/expense-report.models';
import { ReportFormDialogComponent } from '../report-form/report-form-dialog.component';

@Component({
  selector: 'app-report-list',
  standalone: true,
  imports: [
    CommonModule,
    MatTableModule,
    MatSelectModule,
    MatFormFieldModule,
    MatButtonModule,
    MatIconModule,
    MatChipsModule,
    MatProgressSpinnerModule,
    MatDialogModule,
  ],
  templateUrl: './report-list.component.html',
  styleUrl: './report-list.component.scss',
})
export class ReportListComponent implements OnInit {
  reports: ExpenseReportSummaryDto[] = [];
  displayedColumns = ['title', 'status', 'totalAmount'];
  statusFilter = '';
  statuses = ['', 'Draft', 'Submitted', 'Approved', 'Rejected'];
  loading = false;

  constructor(
    private reportService: ExpenseReportService,
    private router: Router,
    private dialog: MatDialog
  ) {}

  ngOnInit(): void {
    this.loadReports();
  }

  loadReports(): void {
    this.loading = true;
    this.reportService.list(this.statusFilter || undefined).subscribe({
      next: (data) => {
        this.reports = data;
        this.loading = false;
      },
      error: () => {
        this.loading = false;
      },
    });
  }

  onFilterChange(status: string): void {
    this.statusFilter = status;
    this.loadReports();
  }

  onRowClick(report: ExpenseReportSummaryDto): void {
    this.router.navigate(['/reports', report.id]);
  }

  openCreateDialog(): void {
    const dialogRef = this.dialog.open(ReportFormDialogComponent, {
      width: '500px',
    });
    dialogRef.afterClosed().subscribe((result) => {
      if (result) this.loadReports();
    });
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

import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatChipsModule } from '@angular/material/chips';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { AdminService } from '../../../core/api/admin.service';
import { ExpenseReportDto, ReportStatus } from '../../../core/models/expense-report.models';

@Component({
  selector: 'app-admin-report-detail',
  standalone: true,
  imports: [
    CommonModule,
    MatCardModule,
    MatTableModule,
    MatButtonModule,
    MatIconModule,
    MatChipsModule,
    MatProgressSpinnerModule,
    MatSnackBarModule,
  ],
  templateUrl: './admin-report-detail.component.html',
  styleUrl: './admin-report-detail.component.scss',
})
export class AdminReportDetailComponent implements OnInit {
  report: ExpenseReportDto | null = null;
  loading = false;
  itemColumns = ['category', 'merchantName', 'amount', 'currency', 'transactionDate'];

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private adminService: AdminService,
    private snackBar: MatSnackBar
  ) {}

  ngOnInit(): void {
    this.loadReport();
  }

  loadReport(): void {
    const id = this.route.snapshot.params['id'];
    this.loading = true;
    this.adminService.getById(id).subscribe({
      next: (data) => {
        this.report = data;
        this.loading = false;
      },
      error: () => (this.loading = false),
    });
  }

  get isSubmitted(): boolean {
    return this.report?.status === ReportStatus.Submitted;
  }

  goBack(): void {
    this.router.navigate(['/admin/reports']);
  }

  approve(): void {
    if (!this.report || !confirm('Approve this report?')) return;
    this.adminService.approve(this.report.id).subscribe(() => {
      this.snackBar.open('Report approved.', 'Close', { duration: 3000 });
      this.loadReport();
    });
  }

  reject(): void {
    if (!this.report || !confirm('Reject this report?')) return;
    this.adminService.reject(this.report.id).subscribe(() => {
      this.snackBar.open('Report rejected.', 'Close', { duration: 3000 });
      this.loadReport();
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

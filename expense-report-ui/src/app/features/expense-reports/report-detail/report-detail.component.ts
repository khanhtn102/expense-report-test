import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatChipsModule } from '@angular/material/chips';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { ExpenseReportService } from '../../../core/api/expense-report.service';
import { ExpenseItemService } from '../../../core/api/expense-item.service';
import {
  ExpenseReportDto,
  ExpenseItemDto,
  ReportStatus,
} from '../../../core/models/expense-report.models';
import { ReportFormDialogComponent } from '../report-form/report-form-dialog.component';
import {
  ItemFormDialogComponent,
  ItemFormDialogData,
} from '../item-form/item-form-dialog.component';

@Component({
  selector: 'app-report-detail',
  standalone: true,
  imports: [
    CommonModule,
    MatCardModule,
    MatTableModule,
    MatButtonModule,
    MatIconModule,
    MatChipsModule,
    MatProgressSpinnerModule,
    MatDialogModule,
    MatSnackBarModule,
  ],
  templateUrl: './report-detail.component.html',
  styleUrl: './report-detail.component.scss',
})
export class ReportDetailComponent implements OnInit {
  report: ExpenseReportDto | null = null;
  loading = false;
  itemColumns = ['category', 'merchantName', 'amount', 'currency', 'transactionDate', 'actions'];

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private reportService: ExpenseReportService,
    private itemService: ExpenseItemService,
    private dialog: MatDialog,
    private snackBar: MatSnackBar
  ) {}

  ngOnInit(): void {
    this.loadReport();
  }

  loadReport(): void {
    const id = this.route.snapshot.params['id'];
    this.loading = true;
    this.reportService.getById(id).subscribe({
      next: (data) => {
        this.report = data;
        this.loading = false;
      },
      error: () => {
        this.loading = false;
      },
    });
  }

  get isDraft(): boolean {
    return this.report?.status === ReportStatus.Draft;
  }

  get isRejected(): boolean {
    return this.report?.status === ReportStatus.Rejected;
  }

  get canSubmit(): boolean {
    return this.isDraft && (this.report?.items?.length ?? 0) > 0;
  }

  goBack(): void {
    this.router.navigate(['/reports']);
  }

  editReport(): void {
    const dialogRef = this.dialog.open(ReportFormDialogComponent, {
      width: '500px',
      data: this.report,
    });
    dialogRef.afterClosed().subscribe((result) => {
      if (result) this.loadReport();
    });
  }

  deleteReport(): void {
    if (!this.report || !confirm('Delete this report?')) return;
    this.reportService.delete(this.report.id).subscribe(() => {
      this.router.navigate(['/reports']);
    });
  }

  submitReport(): void {
    if (!this.report || !confirm('Submit this report for review?')) return;
    this.reportService.submit(this.report.id).subscribe(() => {
      this.snackBar.open('Report submitted.', 'Close', { duration: 3000 });
      this.loadReport();
    });
  }

  resetReport(): void {
    if (!this.report || !confirm('Reset this report to draft?')) return;
    this.reportService.reset(this.report.id).subscribe(() => {
      this.snackBar.open('Report reset to draft.', 'Close', { duration: 3000 });
      this.loadReport();
    });
  }

  openAddItem(): void {
    if (!this.report) return;
    const data: ItemFormDialogData = { reportId: this.report.id };
    const dialogRef = this.dialog.open(ItemFormDialogComponent, { width: '500px', data });
    dialogRef.afterClosed().subscribe((result) => {
      if (result) this.loadReport();
    });
  }

  openEditItem(item: ExpenseItemDto): void {
    if (!this.report) return;
    const data: ItemFormDialogData = { reportId: this.report.id, item };
    const dialogRef = this.dialog.open(ItemFormDialogComponent, { width: '500px', data });
    dialogRef.afterClosed().subscribe((result) => {
      if (result) this.loadReport();
    });
  }

  deleteItem(item: ExpenseItemDto): void {
    if (!this.report || !confirm('Delete this item?')) return;
    this.itemService.delete(this.report.id, item.id).subscribe(() => {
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

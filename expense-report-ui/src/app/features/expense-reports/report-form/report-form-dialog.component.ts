import { Component, Inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { ExpenseReportService } from '../../../core/api/expense-report.service';
import { ExpenseReportDto } from '../../../core/models/expense-report.models';

@Component({
  selector: 'app-report-form-dialog',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
  ],
  templateUrl: './report-form-dialog.component.html',
  styleUrl: './report-form-dialog.component.scss',
})
export class ReportFormDialogComponent {
  form: FormGroup;
  isEdit: boolean;
  loading = false;

  constructor(
    private fb: FormBuilder,
    private reportService: ExpenseReportService,
    private dialogRef: MatDialogRef<ReportFormDialogComponent>,
    @Inject(MAT_DIALOG_DATA) public data: ExpenseReportDto | null
  ) {
    this.isEdit = !!data;
    this.form = this.fb.group({
      title: [data?.title || '', [Validators.required, Validators.maxLength(100)]],
      description: [data?.description || ''],
    });
  }

  onSave(): void {
    if (this.form.invalid) return;
    this.loading = true;

    const request = this.form.value;

    if (this.isEdit && this.data) {
      this.reportService.update(this.data.id, request).subscribe({
        next: () => this.dialogRef.close(true),
        error: () => (this.loading = false),
      });
    } else {
      this.reportService.create(request).subscribe({
        next: () => this.dialogRef.close(true),
        error: () => (this.loading = false),
      });
    }
  }
}

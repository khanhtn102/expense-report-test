import { Component, Inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatNativeDateModule } from '@angular/material/core';
import { MatButtonModule } from '@angular/material/button';
import { ExpenseItemService } from '../../../core/api/expense-item.service';
import { ExpenseItemDto } from '../../../core/models/expense-report.models';

export interface ItemFormDialogData {
  reportId: string;
  item?: ExpenseItemDto;
}

@Component({
  selector: 'app-item-form-dialog',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatDatepickerModule,
    MatNativeDateModule,
    MatButtonModule,
  ],
  templateUrl: './item-form-dialog.component.html',
  styleUrl: './item-form-dialog.component.scss',
})
export class ItemFormDialogComponent {
  form: FormGroup;
  isEdit: boolean;
  loading = false;
  currencies = ['USD', 'EUR', 'GBP', 'VND', 'THB'];
  categories = ['Travel', 'Meals', 'Lodging', 'Transport', 'Supplies', 'Other'];

  constructor(
    private fb: FormBuilder,
    private itemService: ExpenseItemService,
    private dialogRef: MatDialogRef<ItemFormDialogComponent>,
    @Inject(MAT_DIALOG_DATA) public data: ItemFormDialogData
  ) {
    this.isEdit = !!data.item;
    this.form = this.fb.group({
      amount: [data.item?.amount || '', [Validators.required, Validators.min(0.01)]],
      currency: [data.item?.currency || 'USD', [Validators.required]],
      category: [data.item?.category || '', [Validators.required]],
      merchantName: [data.item?.merchantName || '', [Validators.required]],
      transactionDate: [
        data.item?.transactionDate ? new Date(data.item.transactionDate) : new Date(),
        [Validators.required],
      ],
    });
  }

  onSave(): void {
    if (this.form.invalid) return;
    this.loading = true;

    const raw = this.form.value;
    const request = {
      ...raw,
      transactionDate: this.formatDate(raw.transactionDate),
    };

    if (this.isEdit && this.data.item) {
      this.itemService.update(this.data.reportId, this.data.item.id, request).subscribe({
        next: () => this.dialogRef.close(true),
        error: () => (this.loading = false),
      });
    } else {
      this.itemService.add(this.data.reportId, request).subscribe({
        next: () => this.dialogRef.close(true),
        error: () => (this.loading = false),
      });
    }
  }

  private formatDate(date: Date): string {
    const y = date.getFullYear();
    const m = String(date.getMonth() + 1).padStart(2, '0');
    const d = String(date.getDate()).padStart(2, '0');
    return `${y}-${m}-${d}`;
  }
}

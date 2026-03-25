import { HttpInterceptorFn, HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';
import { catchError, throwError } from 'rxjs';

export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const snackBar = inject(MatSnackBar);

  return next(req).pipe(
    catchError((error: HttpErrorResponse) => {
      if (error.status !== 401) {
        const message =
          error.error?.detail ||
          error.error?.title ||
          error.message ||
          'An unexpected error occurred.';
        snackBar.open(message, 'Close', { duration: 5000 });
      }
      return throwError(() => error);
    })
  );
};

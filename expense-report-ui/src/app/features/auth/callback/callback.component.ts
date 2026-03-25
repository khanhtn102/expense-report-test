import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router } from '@angular/router';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { AuthService } from '../../../core/auth/auth.service';

@Component({
  selector: 'app-callback',
  standalone: true,
  imports: [CommonModule, MatProgressSpinnerModule],
  template: `
    <div class="callback-container">
      <mat-spinner diameter="48"></mat-spinner>
      <p>Completing sign in...</p>
    </div>
  `,
  styles: [
    `
      .callback-container {
        display: flex;
        flex-direction: column;
        align-items: center;
        gap: 16px;
        margin-top: 100px;
      }
    `,
  ],
})
export class CallbackComponent implements OnInit {
  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private authService: AuthService
  ) {}

  ngOnInit(): void {
    const code = this.route.snapshot.queryParams['code'];
    if (!code) {
      this.router.navigate(['/login'], { replaceUrl: true });
      return;
    }

    this.authService.exchangeCode(code).subscribe({
      next: () => {
        this.router.navigate(['/reports'], { replaceUrl: true });
      },
      error: () => {
        this.router.navigate(['/login'], {
          replaceUrl: true,
          queryParams: { error: 'SSO sign-in failed. Please try again.' },
        });
      },
    });
  }
}

import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { apiErrorMessage } from '../../../core/api/api-error';
import { AuthService } from '../../../core/auth/auth.service';
import { safeReturnUrl } from '../../../core/auth/return-url';
import { ToastService } from '../../../core/services/toast.service';
import { Icon } from '../../../shared/components/icon/icon';

@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule, RouterLink, Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="container">
      <p class="eyebrow">Welcome back</p>
      <h1 class="display">Sign in</h1>
      <p class="muted">Your bag, wishlist and picks follow you to every device.</p>

      <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
        @if (error(); as message) {
          <p class="form-error" role="alert">{{ message }}</p>
        }
        <label class="field">
          <span>Email</span>
          <input type="email" name="email" formControlName="email" autocomplete="email" inputmode="email"
            [attr.aria-invalid]="invalid('email')" />
          @if (invalid('email')) {
            <small>Enter the email you signed up with</small>
          }
        </label>
        <label class="field">
          <span>Password</span>
          <input type="password" name="password" formControlName="password" autocomplete="current-password"
            [attr.aria-invalid]="invalid('password')" />
          @if (invalid('password')) {
            <small>Enter your password</small>
          }
        </label>
        <button type="submit" class="btn btn-primary btn-block" [disabled]="submitting()">
          {{ submitting() ? 'Signing in…' : 'Sign in' }}
        </button>
        <p class="secure"><app-icon name="shield" [size]="14" /> Your session is kept in a secure, HttpOnly cookie</p>
      </form>

      <p class="switch muted">New to Oreel? <a routerLink="/join" [queryParams]="{ returnUrl }">Create an account</a></p>
    </section>
  `,
  styleUrl: '../auth-page.scss',
})
export class Login {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);

  protected readonly returnUrl = safeReturnUrl(inject(ActivatedRoute).snapshot.queryParamMap.get('returnUrl'));
  protected readonly submitting = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly form = new FormGroup({
    email: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.email] }),
    password: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
  });

  protected invalid(name: keyof typeof this.form.controls): boolean {
    const control = this.form.controls[name];
    return control.invalid && control.touched;
  }

  protected async submit(): Promise<void> {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.error.set(null);
    try {
      const { email, password } = this.form.getRawValue();
      const user = await this.auth.login(email.trim(), password);
      this.toast.show(`Welcome back, ${user.displayName.split(' ')[0]}`);
      await this.router.navigateByUrl(this.returnUrl);
    } catch (error) {
      this.error.set(apiErrorMessage(error, "We couldn't sign you in. Please try again."));
    } finally {
      this.submitting.set(false);
    }
  }
}

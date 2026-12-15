import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { apiErrorMessage } from '../../../core/api/api-error';
import { AuthService } from '../../../core/auth/auth.service';
import { safeReturnUrl } from '../../../core/auth/return-url';
import { ToastService } from '../../../core/services/toast.service';
import { Icon } from '../../../shared/components/icon/icon';

/** Mirrors oreel-api's password policy so shoppers get instant feedback. */
const PASSWORD_POLICY = /^(?=.*[A-Za-z])(?=.*\d).{8,}$/;

@Component({
  selector: 'app-register',
  imports: [ReactiveFormsModule, RouterLink, Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="container">
      <p class="eyebrow">Join Oreel</p>
      <h1 class="display">Create your account</h1>
      <p class="muted">Save favourites, follow picks and check out in a tap.</p>

      <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
        @if (error(); as message) {
          <p class="form-error" role="alert">{{ message }}</p>
        }
        <label class="field">
          <span>Your name</span>
          <input type="text" name="displayName" formControlName="displayName" autocomplete="name"
            [attr.aria-invalid]="invalid('displayName')" />
          @if (invalid('displayName')) {
            <small>Tell us what to call you</small>
          }
        </label>
        <label class="field">
          <span>Email</span>
          <input type="email" name="email" formControlName="email" autocomplete="email" inputmode="email"
            [attr.aria-invalid]="invalid('email')" />
          @if (invalid('email')) {
            <small>Enter a valid email address</small>
          }
        </label>
        <label class="field">
          <span>Password</span>
          <input type="password" name="password" formControlName="password" autocomplete="new-password"
            [attr.aria-invalid]="invalid('password')" />
          @if (invalid('password')) {
            <small>Use at least 8 characters, with a letter and a number</small>
          }
        </label>
        <button type="submit" class="btn btn-primary btn-block" [disabled]="submitting()">
          {{ submitting() ? 'Creating your account…' : 'Create account' }}
        </button>
        <p class="secure"><app-icon name="shield" [size]="14" /> Your session is kept in a secure, HttpOnly cookie</p>
      </form>

      <p class="switch muted">Already have an account? <a routerLink="/sign-in" [queryParams]="{ returnUrl }">Sign in</a></p>
    </section>
  `,
  styleUrl: '../auth-page.scss',
})
export class Register {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);

  protected readonly returnUrl = safeReturnUrl(inject(ActivatedRoute).snapshot.queryParamMap.get('returnUrl'));
  protected readonly submitting = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly form = new FormGroup({
    displayName: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(60)] }),
    email: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.email] }),
    password: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.pattern(PASSWORD_POLICY)] }),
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
      const { displayName, email, password } = this.form.getRawValue();
      const user = await this.auth.register(displayName.trim(), email.trim(), password);
      this.toast.show(`Welcome to Oreel, ${user.displayName.split(' ')[0]}`);
      await this.router.navigateByUrl(this.returnUrl);
    } catch (error) {
      this.error.set(apiErrorMessage(error, "We couldn't create your account. Please try again."));
    } finally {
      this.submitting.set(false);
    }
  }
}

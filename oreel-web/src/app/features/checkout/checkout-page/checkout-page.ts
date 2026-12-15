import { ChangeDetectionStrategy, Component, DOCUMENT, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { apiErrorMessage } from '../../../core/api/api-error';
import { ShippingAddress } from '../../../core/api/api.models';
import { AuthService } from '../../../core/auth/auth.service';
import { PaymentMethod } from '../../../core/models/catalog.models';
import { CurrencyService } from '../../../core/services/currency.service';
import { CartStore } from '../../../state/cart/cart.store';
import { CheckoutService, paymentDestination } from '../../../state/cart/checkout.service';
import { Icon, IconName } from '../../../shared/components/icon/icon';
import { MoneyPipe } from '../../../shared/pipes/money.pipe';

const COUNTRIES = [
  { code: 'NG', name: 'Nigeria' },
  { code: 'GH', name: 'Ghana' },
  { code: 'KE', name: 'Kenya' },
  { code: 'ZA', name: 'South Africa' },
  { code: 'GB', name: 'United Kingdom' },
  { code: 'US', name: 'United States' },
  { code: 'FR', name: 'France' },
  { code: 'DE', name: 'Germany' },
];

const PAYMENT_OPTIONS: { key: PaymentMethod; label: string; icon: IconName }[] = [
  { key: 'card', label: 'Card', icon: 'card' },
  { key: 'crypto', label: 'Crypto', icon: 'coin' },
];

/** Delivery details and payment method; the server prices, reserves stock and starts payment. */
@Component({
  selector: 'app-checkout-page',
  imports: [ReactiveFormsModule, RouterLink, Icon, MoneyPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './checkout-page.html',
  styleUrl: './checkout-page.scss',
})
export class CheckoutPage {
  protected readonly cart = inject(CartStore);
  protected readonly currency = inject(CurrencyService);
  private readonly checkout = inject(CheckoutService);
  private readonly router = inject(Router);
  private readonly document = inject(DOCUMENT);

  protected readonly countries = COUNTRIES;
  protected readonly paymentOptions = PAYMENT_OPTIONS;
  protected readonly placing = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly payment = signal<PaymentMethod>(
    inject(ActivatedRoute).snapshot.queryParamMap.get('payment') === 'crypto' ? 'crypto' : 'card',
  );

  protected readonly form = new FormGroup({
    fullName: new FormControl(inject(AuthService).user()?.displayName ?? '', { nonNullable: true, validators: [Validators.required] }),
    phone: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.pattern(/^\+?[0-9 ()-]{7,20}$/)] }),
    line1: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    line2: new FormControl('', { nonNullable: true }),
    city: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    region: new FormControl('', { nonNullable: true }),
    postalCode: new FormControl('', { nonNullable: true }),
    country: new FormControl('NG', { nonNullable: true, validators: [Validators.required] }),
  });

  protected invalid(name: keyof typeof this.form.controls): boolean {
    const control = this.form.controls[name];
    return control.invalid && control.touched;
  }

  protected async placeOrder(): Promise<void> {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.placing.set(true);
    this.error.set(null);
    try {
      const { order, payment } = await this.checkout.placeOrder(this.address(), this.payment());
      const destination = paymentDestination(payment.redirectUrl, this.document.location.origin);
      if (destination.kind === 'external') {
        this.document.location.assign(destination.url);
      } else if (destination.kind === 'internal') {
        const separator = destination.path.includes('?') ? '&' : '?';
        await this.router.navigateByUrl(`${destination.path}${separator}order=${encodeURIComponent(order.number)}`);
      } else {
        await this.router.navigateByUrl(`/orders?placed=${encodeURIComponent(order.number)}`);
      }
    } catch (error) {
      this.error.set(apiErrorMessage(error, "We couldn't place your order. Please try again."));
    } finally {
      this.placing.set(false);
    }
  }

  private address(): ShippingAddress {
    const v = this.form.getRawValue();
    const optional = (value: string) => value.trim() || null;
    return {
      fullName: v.fullName.trim(),
      phone: v.phone.trim(),
      line1: v.line1.trim(),
      line2: optional(v.line2),
      city: v.city.trim(),
      region: optional(v.region),
      postalCode: optional(v.postalCode),
      country: v.country,
    };
  }
}

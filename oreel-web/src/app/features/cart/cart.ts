import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PaymentMethod } from '../../core/models/catalog.models';
import { ToastService } from '../../core/services/toast.service';
import { CartStore } from '../../state/cart/cart.store';
import { Icon, IconName } from '../../shared/components/icon/icon';
import { ProductArt } from '../../shared/components/product-art/product-art';
import { MoneyPipe } from '../../shared/pipes/money.pipe';

interface PaymentOption {
  key: PaymentMethod;
  label: string;
  hint: string;
  icon: IconName;
}

@Component({
  selector: 'app-cart',
  imports: [RouterLink, Icon, ProductArt, MoneyPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './cart.html',
  styleUrl: './cart.scss',
})
export class Cart {
  protected readonly cart = inject(CartStore);
  private readonly toast = inject(ToastService);

  protected readonly payment = signal<PaymentMethod>('card');
  protected readonly paymentOptions: PaymentOption[] = [
    { key: 'card', label: 'Card', hint: 'Visa, Mastercard, Verve', icon: 'card' },
    { key: 'crypto', label: 'Crypto', hint: 'BTC, ETH, USDC', icon: 'coin' },
  ];

  protected checkout(): void {
    // Checkout flows land in Milestone 3 (feature/checkout-fiat, feature/checkout-crypto).
    this.toast.show(this.payment() === 'crypto' ? 'Crypto checkout is coming soon' : 'Card checkout is coming soon');
  }
}

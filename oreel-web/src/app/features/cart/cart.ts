import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { apiErrorMessage } from '../../core/api/api-error';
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
  private readonly router = inject(Router);

  protected readonly payment = signal<PaymentMethod>('card');
  protected readonly paymentOptions: PaymentOption[] = [
    { key: 'card', label: 'Card', hint: 'Visa, Mastercard, Verve', icon: 'card' },
    { key: 'crypto', label: 'Crypto', hint: 'BTC, ETH, USDC', icon: 'coin' },
  ];

  protected async setQty(key: string, qty: number): Promise<void> {
    try {
      await this.cart.setQty(key, qty);
    } catch (error) {
      this.toast.show(apiErrorMessage(error));
    }
  }

  protected checkout(): void {
    if (this.cart.lines().some((l) => !l.inStock)) {
      this.toast.show('Remove sold-out pieces before checking out');
      return;
    }
    void this.router.navigate(['/checkout'], { queryParams: { payment: this.payment() } });
  }
}

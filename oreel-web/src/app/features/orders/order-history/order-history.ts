import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { apiErrorMessage } from '../../../core/api/api-error';
import { CatalogService } from '../../../core/services/catalog.service';
import { ToastService } from '../../../core/services/toast.service';
import { OrdersStore } from '../../../state/orders/orders.store';
import { Icon } from '../../../shared/components/icon/icon';
import { ProductArt } from '../../../shared/components/product-art/product-art';
import { MoneyPipe } from '../../../shared/pipes/money.pipe';
import { ORDER_STATUS, ORDER_STEPS } from '../order-status';

@Component({
  selector: 'app-order-history',
  imports: [RouterLink, DatePipe, Icon, ProductArt, MoneyPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './order-history.html',
  styleUrl: './order-history.scss',
})
export class OrderHistory {
  private readonly orders = inject(OrdersStore);
  private readonly catalog = inject(CatalogService);
  private readonly toast = inject(ToastService);

  protected readonly status = ORDER_STATUS;
  protected readonly steps = ORDER_STEPS;
  protected readonly loading = computed(() => !this.orders.loaded());
  protected readonly cancelling = signal<string | null>(null);
  /** Set after checkout, so the new order can be highlighted. */
  protected readonly placed = inject(ActivatedRoute).snapshot.queryParamMap.get('placed');

  protected readonly list = computed(() =>
    this.orders.orders().map((o) => ({
      ...o,
      items: o.lines.map((line) => {
        const product = this.catalog.product(line.productId);
        return { line, hex: product?.colors.find((c) => c.name === line.color)?.hex ?? line.tone };
      }),
    })),
  );

  constructor() {
    this.orders.load().catch((error) => this.toast.show(apiErrorMessage(error, "We couldn't load your orders.")));
  }

  protected async cancel(number: string): Promise<void> {
    this.cancelling.set(number);
    try {
      await this.orders.cancel(number);
      this.toast.show(`Order ${number} cancelled`);
    } catch (error) {
      this.toast.show(apiErrorMessage(error));
    } finally {
      this.cancelling.set(null);
    }
  }
}

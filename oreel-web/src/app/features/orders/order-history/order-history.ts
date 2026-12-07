import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { OrderRepository } from '../../../core/data/repositories';
import { CatalogService } from '../../../core/services/catalog.service';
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
  private readonly orders = inject(OrderRepository);
  private readonly catalog = inject(CatalogService);

  protected readonly status = ORDER_STATUS;
  protected readonly steps = ORDER_STEPS;

  protected readonly list = computed(() =>
    [...this.orders.all()]
      .sort((a, b) => b.placedAt.localeCompare(a.placedAt))
      .map((o) => ({
        ...o,
        totalCents: o.lines.reduce((n, l) => n + l.unitPriceCents * l.qty, 0),
        items: o.lines.map((l) => ({ line: l, product: this.catalog.product(l.productId) })),
      })),
  );
}

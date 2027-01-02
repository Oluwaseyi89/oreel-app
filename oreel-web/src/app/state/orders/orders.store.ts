import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { OrderDto, PagedResult } from '../../core/api/api.models';
import { Order, OrderStatus, PaymentMethod, Silhouette } from '../../core/models/catalog.models';
import { apiPath } from '../../core/api/api-paths';

/** API order → view model. */
export function toOrder(dto: OrderDto): Order {
  return {
    id: dto.number,
    placedAt: dto.placedAt,
    status: dto.status as OrderStatus,
    payment: dto.payment as PaymentMethod,
    subtotalCents: dto.subtotalCents,
    shippingCents: dto.shippingCents,
    totalCents: dto.totalCents,
    currency: dto.currency,
    chargeTotalMinor: dto.chargeTotalMinor,
    carrier: dto.carrier,
    trackingNumber: dto.trackingNumber,
    canCancel: dto.canCancel,
    lines: dto.lines.map((l) => ({
      productId: l.productSlug,
      productName: l.productName,
      brand: l.brand,
      color: l.color,
      size: l.size,
      qty: l.quantity,
      unitPriceCents: l.unitPriceCents,
      silhouette: l.silhouette as Silhouette,
      tone: l.tone,
      returnableUntil: l.returnableUntil,
    })),
  };
}

/** The signed-in shopper's orders, newest first. */
@Injectable({ providedIn: 'root' })
export class OrdersStore {
  private readonly http = inject(HttpClient);
  private readonly list = signal<Order[]>([]);
  private readonly fetched = signal(false);

  readonly orders = this.list.asReadonly();
  readonly loaded = this.fetched.asReadonly();

  byId(number: string): Order | undefined {
    return this.list().find((o) => o.id === number);
  }

  async load(): Promise<void> {
    const page = await firstValueFrom(this.http.get<PagedResult<OrderDto>>(apiPath('orders'), { params: { page: 1, pageSize: 50 } }));
    this.list.set(page.items.map(toOrder));
    this.fetched.set(true);
  }

  /** Cancels an order that hasn't been paid yet; its items go back on sale. */
  async cancel(number: string): Promise<void> {
    const updated = toOrder(await firstValueFrom(this.http.post<OrderDto>(apiPath(`orders/${number}/cancel`), null)));
    this.list.update((list) => list.map((o) => (o.id === number ? updated : o)));
  }
}

import { Injectable, inject } from '@angular/core';
import { Category, Department, Order, Pick, Product } from '../models/catalog.models';
import { MockOrderRepository, MockPickRepository, MockProductRepository } from './mock-catalog.repository';

/**
 * Data-access contracts, split per bounded context (catalog / social / orders)
 * so consumers depend only on what they use. Each defaults to the mock
 * implementation; swap in an HTTP-backed class in app.config.ts once the
 * matching oreel-api endpoints land — no component changes required.
 */

@Injectable({ providedIn: 'root', useFactory: () => inject(MockProductRepository) })
export abstract class ProductRepository {
  abstract departments(): readonly Department[];
  abstract categories(): readonly Category[];
  abstract all(): readonly Product[];
  abstract byId(id: string): Product | undefined;
}

@Injectable({ providedIn: 'root', useFactory: () => inject(MockPickRepository) })
export abstract class PickRepository {
  abstract all(): readonly Pick[];
  abstract byId(id: string): Pick | undefined;
}

@Injectable({ providedIn: 'root', useFactory: () => inject(MockOrderRepository) })
export abstract class OrderRepository {
  abstract all(): readonly Order[];
  abstract byId(id: string): Order | undefined;
}

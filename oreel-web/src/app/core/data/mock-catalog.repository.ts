import { Injectable } from '@angular/core';
import { Category, Department, Order, Pick, Product } from '../models/catalog.models';
import { CATEGORIES, DEPARTMENTS, ORDERS, PICKS, PRODUCTS } from './mock-catalog';
import type { OrderRepository, PickRepository, ProductRepository } from './repositories';

/** In-memory repositories backed by mock-catalog.ts, one per contract. */

@Injectable({ providedIn: 'root' })
export class MockProductRepository implements ProductRepository {
  departments(): readonly Department[] {
    return DEPARTMENTS;
  }

  categories(): readonly Category[] {
    return CATEGORIES;
  }

  all(): readonly Product[] {
    return PRODUCTS;
  }

  byId(id: string): Product | undefined {
    return PRODUCTS.find((p) => p.id === id);
  }
}

@Injectable({ providedIn: 'root' })
export class MockPickRepository implements PickRepository {
  all(): readonly Pick[] {
    return PICKS;
  }

  byId(id: string): Pick | undefined {
    return PICKS.find((p) => p.id === id);
  }
}

@Injectable({ providedIn: 'root' })
export class MockOrderRepository implements OrderRepository {
  all(): readonly Order[] {
    return ORDERS;
  }

  byId(id: string): Order | undefined {
    return ORDERS.find((o) => o.id === id);
  }
}

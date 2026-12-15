import { Injectable, inject } from '@angular/core';
import { Category, Department, Pick, Product } from '../models/catalog.models';
import { HttpPickRepository, HttpProductRepository } from './http-catalog.repository';

/**
 * Read contracts for the storefront, split per bounded context so consumers depend only on what
 * they use. Reads are synchronous and signal-backed: they re-evaluate inside computed() once
 * load() has fetched data from oreel-api.
 */

@Injectable({ providedIn: 'root', useFactory: () => inject(HttpProductRepository) })
export abstract class ProductRepository {
  abstract departments(): readonly Department[];
  abstract categories(): readonly Category[];
  abstract all(): readonly Product[];
  abstract byId(id: string): Product | undefined;
  abstract load(): Promise<void>;
}

@Injectable({ providedIn: 'root', useFactory: () => inject(HttpPickRepository) })
export abstract class PickRepository {
  abstract all(): readonly Pick[];
  abstract byId(id: string): Pick | undefined;
  /** (Re)loads picks; signed in, each pick says whether the shopper saved it. */
  abstract load(): Promise<void>;
}

import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { DepartmentDto, PagedResult, PickDto, ProductDto } from '../api/api.models';
import { Category, Department, Pick, Product } from '../models/catalog.models';
import { toCatalogTaxonomy, toPick, toProduct } from './catalog.mapper';
import type { PickRepository, ProductRepository } from './repositories';
import { apiPath } from '../api/api-paths';

const PAGE_SIZE = 100;

/** Fetches every page of a paged oreel-api list. */
async function loadAllPages<T>(http: HttpClient, url: string): Promise<T[]> {
  const items: T[] = [];
  for (let page = 1; ; page++) {
    const result = await firstValueFrom(http.get<PagedResult<T>>(url, { params: { page, pageSize: PAGE_SIZE } }));
    items.push(...result.items);
    if (page >= result.totalPages) return items;
  }
}

/** The published catalog, held in signals so every screen reacts once it arrives. */
@Injectable({ providedIn: 'root' })
export class HttpProductRepository implements ProductRepository {
  private readonly http = inject(HttpClient);
  private readonly taxonomy = signal<{ departments: Department[]; categories: Category[] }>({ departments: [], categories: [] });
  private readonly products = signal<Product[]>([]);
  private readonly bySlug = computed(() => new Map(this.products().map((p) => [p.id, p])));

  departments(): readonly Department[] {
    return this.taxonomy().departments;
  }

  categories(): readonly Category[] {
    return this.taxonomy().categories;
  }

  all(): readonly Product[] {
    return this.products();
  }

  byId(id: string): Product | undefined {
    return this.bySlug().get(id);
  }

  async load(): Promise<void> {
    const [departments, products] = await Promise.all([
      firstValueFrom(this.http.get<DepartmentDto[]>(apiPath('catalog/departments'))),
      loadAllPages<ProductDto>(this.http, apiPath('catalog/products')),
    ]);
    this.taxonomy.set(toCatalogTaxonomy(departments));
    this.products.set(products.map(toProduct));
  }
}

/** Community picks. */
@Injectable({ providedIn: 'root' })
export class HttpPickRepository implements PickRepository {
  private readonly http = inject(HttpClient);
  private readonly picks = signal<Pick[]>([]);

  all(): readonly Pick[] {
    return this.picks();
  }

  byId(id: string): Pick | undefined {
    return this.picks().find((p) => p.id === id);
  }

  async load(): Promise<void> {
    this.picks.set((await loadAllPages<PickDto>(this.http, apiPath('picks'))).map(toPick));
  }
}

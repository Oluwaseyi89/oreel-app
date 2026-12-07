import { Product } from './catalog.models';

/** Price of one unit of a product in the given size (USD cents). */
export function unitPriceCents(product: Product, size?: string | null): number {
  return (size && product.sizePriceCents?.[size]) || product.priceCents;
}

/** Lowest price across sizes — what cards show as "From …". */
export function fromPriceCents(product: Product): number {
  return Math.min(...product.sizes.map((s) => unitPriceCents(product, s)));
}

/** True when sizes are priced differently (e.g. perfume volumes, wig lengths). */
export function hasVariablePrice(product: Product): boolean {
  return new Set(product.sizes.map((s) => unitPriceCents(product, s))).size > 1;
}

/** Compare-at (pre-sale) price applies to the base price only. */
export function compareAtCentsFor(product: Product, size?: string | null): number | undefined {
  return unitPriceCents(product, size) === product.priceCents ? product.compareAtCents : undefined;
}

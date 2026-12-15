import { Product, ProductVariant } from './catalog.models';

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

/** The exact colour/size combination the shopper picked, if the product offers it. */
export function findVariant(product: Product, colorIndex: number, size: string): ProductVariant | undefined {
  const color = product.colors[colorIndex]?.name;
  return product.variants.find((v) => v.color === color && v.size === size);
}

import { DepartmentDto, PickDto, ProductDto } from '../api/api.models';
import { Category, CategorySlug, Department, DepartmentSlug, Pick, Product, ProductBadge, Silhouette } from '../models/catalog.models';

const BADGES: readonly ProductBadge[] = ['New', 'Sale', 'Limited'];

/** API product → view model. Per-size prices are rebuilt from the variants. */
export function toProduct(dto: ProductDto): Product {
  return {
    id: dto.slug,
    productId: dto.id,
    name: dto.name,
    brand: dto.brand,
    category: dto.category as CategorySlug,
    silhouette: dto.silhouette as Silhouette,
    priceCents: dto.priceCents,
    compareAtCents: dto.compareAtCents ?? undefined,
    colors: dto.colors,
    sizes: dto.sizes,
    sizePriceCents: sizePrices(dto),
    badge: BADGES.find((b) => b === dto.badge),
    description: dto.description,
    details: dto.details,
    rating: dto.rating,
    reviewCount: dto.reviewCount,
    isHazmat: dto.isHazmat,
    variants: dto.variants.map((v) => ({
      id: v.id,
      color: v.color,
      size: v.size,
      priceCents: v.priceCents,
      compareAtCents: v.compareAtCents,
      inStock: v.inStock,
    })),
  };
}

/** Departments carry their categories; the UI keeps them as two flat lists. */
export function toCatalogTaxonomy(dtos: readonly DepartmentDto[]): { departments: Department[]; categories: Category[] } {
  return {
    departments: dtos.map((d) => ({
      slug: d.slug as DepartmentSlug,
      label: d.label,
      tagline: d.tagline,
      silhouette: d.silhouette as Silhouette,
      tone: d.tone,
      colorLabel: d.colorLabel,
      sizeLabel: d.sizeLabel,
      detailsLabel: d.detailsLabel,
      returnsNote: d.returnsNote,
    })),
    categories: dtos.flatMap((d) =>
      d.categories.map((c) => ({
        slug: c.slug as CategorySlug,
        department: d.slug as DepartmentSlug,
        label: c.label,
        silhouette: c.silhouette as Silhouette,
        tone: c.tone,
      })),
    ),
  };
}

/** API pick → view model; `saves` excludes the viewer's own save, which SavedStore tracks. */
export function toPick(dto: PickDto): Pick {
  return {
    id: dto.slug,
    title: dto.title,
    curator: dto.curator,
    curatorHandle: dto.curatorHandle,
    mood: dto.mood,
    productIds: dto.products.map((p) => p.slug),
    saves: dto.saves - (dto.savedByMe ? 1 : 0),
    savedByMe: dto.savedByMe,
  };
}

/** Sizes priced above the "from" price, as the pricing helpers expect. */
function sizePrices(dto: ProductDto): Partial<Record<string, number>> | undefined {
  const bySize: Record<string, number> = {};
  for (const v of dto.variants) {
    bySize[v.size] = Math.min(bySize[v.size] ?? Infinity, v.priceCents);
  }
  const overrides = Object.entries(bySize).filter(([, price]) => price !== dto.priceCents);
  return overrides.length ? Object.fromEntries(overrides) : undefined;
}

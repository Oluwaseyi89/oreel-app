/**
 * Client-side shapes for the catalog, picks and orders, mapped from oreel-api responses
 * (see core/data/catalog.mapper.ts) so the UI never depends on the wire format.
 */

/** Top-level business lines. Each brings its own vocabulary (see Department). */
export type DepartmentSlug = 'fashion' | 'hair' | 'beauty' | 'fragrance';

export type CategorySlug =
  // fashion
  | 'dresses'
  | 'tops'
  | 'outerwear'
  | 'skirts'
  | 'trousers'
  | 'bags'
  | 'shoes'
  // hair
  | 'wigs'
  | 'extensions'
  | 'haircare'
  // beauty
  | 'makeup'
  | 'skincare'
  // fragrance
  | 'perfume'
  | 'body-mists';

export type Silhouette =
  | 'dress'
  | 'top'
  | 'jacket'
  | 'skirt'
  | 'trousers'
  | 'bag'
  | 'heel'
  | 'wig'
  | 'bundle'
  | 'lipstick'
  | 'palette'
  | 'jar'
  | 'serum'
  | 'perfume';

/**
 * A business line and the copy that differs across it. Screens read these labels
 * instead of branching on the department, so adding a line is a data change only.
 */
export interface Department {
  slug: DepartmentSlug;
  label: string;
  tagline: string;
  silhouette: Silhouette;
  tone: string;
  /** Label for the colour axis: "Colour", "Shade". */
  colorLabel: string;
  /** Label for the size axis: "Size", "Length", "Volume". */
  sizeLabel: string;
  /** Accordion heading for product details: "Details & care", "Ingredients & use". */
  detailsLabel: string;
  returnsNote: string;
}

export interface Category {
  slug: CategorySlug;
  department: DepartmentSlug;
  label: string;
  silhouette: Silhouette;
  tone: string;
}

export interface ProductColor {
  name: string;
  hex: string;
}

export type ProductBadge = 'New' | 'Sale' | 'Limited';

/** One purchasable colour/size combination: what goes in the bag. */
export interface ProductVariant {
  id: string;
  color: string;
  size: string;
  priceCents: number;
  compareAtCents: number | null;
  inStock: boolean;
}

export interface Product {
  /** URL slug: routes, picks and the wishlist refer to products by it. */
  id: string;
  /** oreel-api's product id. */
  productId?: string;
  name: string;
  brand: string;
  category: CategorySlug;
  silhouette: Silhouette;
  /** Canonical base price in USD minor units (cents), converted at display time. */
  priceCents: number;
  compareAtCents?: number;
  /** Colours, or shades for cosmetics and hair. */
  colors: ProductColor[];
  /** Sizes, lengths (hair) or volumes (fragrance). */
  sizes: string[];
  /** Per-size price overrides, e.g. 100 ml vs 30 ml. Sizes not listed cost priceCents. */
  sizePriceCents?: Partial<Record<string, number>>;
  badge?: ProductBadge;
  description: string;
  details: string[];
  rating: number;
  reviewCount: number;
  variants: ProductVariant[];
  /** Ships as a flammable liquid (perfume); some destinations are restricted. */
  isHazmat?: boolean;
}

/** A user-curated board of products — the social "picks" unit. */
export interface Pick {
  id: string;
  title: string;
  curator: string;
  curatorHandle: string;
  productIds: string[];
  /** Saves by other shoppers; the current shopper's own save is tracked by SavedStore. */
  saves: number;
  mood: string;
  savedByMe?: boolean;
}

/** Mirrors the backend order state machine (Plan.md §3.6). */
export type OrderStatus =
  | 'Pending'
  | 'PaymentProcessing'
  | 'Paid'
  | 'Fulfilling'
  | 'Shipped'
  | 'Delivered'
  | 'Cancelled'
  | 'Refunded';

export type PaymentMethod = 'card' | 'crypto';

export interface OrderLine {
  /** Product slug, for linking back to the product page. */
  productId: string;
  productName: string;
  brand: string;
  color: string;
  size: string;
  qty: number;
  unitPriceCents: number;
  silhouette: Silhouette;
  tone: string;
  returnableUntil: string | null;
}

export interface Order {
  /** Order number shown to shoppers, e.g. OR7K3M9QXT. */
  id: string;
  placedAt: string;
  status: OrderStatus;
  payment: PaymentMethod;
  lines: OrderLine[];
  subtotalCents: number;
  shippingCents: number;
  totalCents: number;
  /** Currency the order was charged in, and the amount in its minor units. */
  currency: string;
  chargeTotalMinor: number;
  carrier: string | null;
  trackingNumber: string | null;
  canCancel: boolean;
}

/**
 * Client-side shapes for the catalog, picks and orders.
 * They mirror the oreel-api data model (Plan.md §3.3) closely enough that the mock
 * data source can be swapped for real endpoints without touching the UI.
 */

export type CategorySlug = 'dresses' | 'tops' | 'outerwear' | 'skirts' | 'trousers' | 'bags' | 'shoes';

export type Silhouette = 'dress' | 'top' | 'jacket' | 'skirt' | 'trousers' | 'bag' | 'heel';

export interface Category {
  slug: CategorySlug;
  label: string;
  silhouette: Silhouette;
  tone: string;
}

export interface ProductColor {
  name: string;
  hex: string;
}

export type ProductBadge = 'New' | 'Sale' | 'Limited';

export interface Product {
  id: string;
  name: string;
  brand: string;
  category: CategorySlug;
  silhouette: Silhouette;
  /** Canonical price in USD minor units (cents), converted at display time. */
  priceCents: number;
  compareAtCents?: number;
  colors: ProductColor[];
  sizes: string[];
  badge?: ProductBadge;
  description: string;
  details: string[];
  rating: number;
  reviewCount: number;
}

/** A user-curated board of products — the social "picks" unit. */
export interface Pick {
  id: string;
  title: string;
  curator: string;
  curatorHandle: string;
  productIds: string[];
  saves: number;
  mood: string;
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
  productId: string;
  colorIndex: number;
  size: string;
  qty: number;
  unitPriceCents: number;
}

export interface Order {
  id: string;
  placedAt: string;
  status: OrderStatus;
  payment: PaymentMethod;
  lines: OrderLine[];
}

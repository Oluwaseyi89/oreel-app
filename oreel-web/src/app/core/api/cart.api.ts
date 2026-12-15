import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { CartDto } from './api.models';

/** oreel-api's bag endpoints. Guests address a bag by id; shoppers also have their own. */
@Injectable({ providedIn: 'root' })
export class CartApi {
  private readonly http = inject(HttpClient);

  create(): Observable<CartDto> {
    return this.http.post<CartDto>('/api/carts', null);
  }

  get(cartId: string): Observable<CartDto> {
    return this.http.get<CartDto>(`/api/carts/${cartId}`);
  }

  mine(): Observable<CartDto> {
    return this.http.get<CartDto>('/api/me/cart');
  }

  /** Sets a line's quantity; 0 removes it. */
  setLine(cartId: string, variantId: string, quantity: number): Observable<CartDto> {
    return this.http.put<CartDto>(`/api/carts/${cartId}/lines/${variantId}`, { quantity });
  }

  /** Folds a guest bag into the signed-in shopper's bag. */
  claim(cartId: string): Observable<CartDto> {
    return this.http.post<CartDto>(`/api/carts/${cartId}/claim`, null);
  }
}

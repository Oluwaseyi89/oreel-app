import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import { CheckoutService } from '../../../state/cart/checkout.service';
import { SandboxPayment } from './sandbox-payment';

describe('SandboxPayment', () => {
  const setup = () => {
    const calls: unknown[][] = [];
    TestBed.configureTestingModule({
      imports: [SandboxPayment],
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({ reference: 'sbx_1' }), queryParamMap: convertToParamMap({ order: 'OR1' }) } },
        },
        { provide: CheckoutService, useValue: { completeSandboxPayment: (...args: unknown[]) => (calls.push(args), Promise.resolve()) } },
      ],
    });
    const navigated: unknown[][] = [];
    TestBed.inject(Router).navigate = ((...args: unknown[]) => (navigated.push(args), Promise.resolve(true))) as Router['navigate'];
    const fixture = TestBed.createComponent(SandboxPayment);
    fixture.detectChanges();
    return { fixture, calls, navigated, el: fixture.nativeElement as HTMLElement };
  };

  it.each([
    ['Approve payment', true],
    ['Decline payment', false],
  ])('%s settles the sandbox payment and shows the order', async (label, approve) => {
    const { fixture, calls, navigated, el } = setup();

    [...el.querySelectorAll('button')].find((b) => b.textContent?.includes(label))!.click();
    await fixture.whenStable();

    expect(calls).toEqual([['sbx_1', approve]]);
    expect(navigated).toEqual([[['/orders'], { queryParams: { placed: 'OR1' } }]]);
  });
});

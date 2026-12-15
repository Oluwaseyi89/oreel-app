import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { Login } from './login';

describe('Login', () => {
  const setup = (login: () => Promise<unknown>, returnUrl?: string) => {
    const calls: unknown[][] = [];
    TestBed.configureTestingModule({
      imports: [Login],
      providers: [
        provideRouter([]),
        { provide: ActivatedRoute, useValue: { snapshot: { queryParamMap: convertToParamMap(returnUrl ? { returnUrl } : {}) } } },
        { provide: AuthService, useValue: { login: (...args: unknown[]) => (calls.push(args), login()) } },
      ],
    });
    const navigated: string[] = [];
    TestBed.inject(Router).navigateByUrl = ((url: string) => (navigated.push(url), Promise.resolve(true))) as Router['navigateByUrl'];
    const fixture = TestBed.createComponent(Login);
    fixture.detectChanges();
    return { fixture, calls, navigated, el: fixture.nativeElement as HTMLElement };
  };

  const fill = (el: HTMLElement, name: string, value: string) => {
    const input = el.querySelector<HTMLInputElement>(`input[name="${name}"]`)!;
    input.value = value;
    input.dispatchEvent(new Event('input'));
  };

  it('signs in and returns to where the shopper was', async () => {
    const { fixture, calls, navigated, el } = setup(() => Promise.resolve({ displayName: 'Ada Obi' }), '/checkout');

    fill(el, 'email', 'ada@oreel.test');
    fill(el, 'password', 's3cret-pass');
    el.querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();

    expect(calls).toEqual([['ada@oreel.test', 's3cret-pass']]);
    expect(navigated.at(-1)).toBe('/checkout');
  });

  it('does not submit an incomplete form', async () => {
    const { fixture, calls, el } = setup(() => Promise.resolve({}));

    el.querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();

    expect(calls).toEqual([]);
  });

  it("shows the API's reason when sign-in fails", async () => {
    const failure = new HttpErrorResponse({ status: 401, error: { detail: 'Email or password is incorrect.' } });
    const { fixture, el } = setup(() => Promise.reject(failure));

    fill(el, 'email', 'ada@oreel.test');
    fill(el, 'password', 'wrong-pass1');
    el.querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();
    fixture.detectChanges();

    expect(el.querySelector('[role="alert"]')?.textContent).toContain('Email or password is incorrect.');
  });
});

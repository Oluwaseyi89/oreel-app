import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { Login } from './login';

describe('Login', () => {
  const setup = (login: () => Promise<unknown>, returnUrl?: string) => {
    const calls: unknown[][] = [];
    TestBed.configureTestingModule({
      imports: [Login],
      providers: [
        provideRouter([{ path: '**', children: [] }]),
        { provide: AuthService, useValue: { login: (...args: unknown[]) => (calls.push(args), login()) } },
      ],
    });
    const router = TestBed.inject(Router);
    const navigated: string[] = [];
    router.navigateByUrl = ((url: string) => (navigated.push(url), Promise.resolve(true))) as Router['navigateByUrl'];
    return TestBed.runInInjectionContext(async () => {
      await router.navigateByUrl(returnUrl ? `/sign-in?returnUrl=${encodeURIComponent(returnUrl)}` : '/sign-in');
      const fixture = TestBed.createComponent(Login);
      fixture.detectChanges();
      return { fixture, calls, navigated, el: fixture.nativeElement as HTMLElement };
    });
  };

  const fill = (el: HTMLElement, name: string, value: string) => {
    const input = el.querySelector<HTMLInputElement>(`input[name="${name}"]`)!;
    input.value = value;
    input.dispatchEvent(new Event('input'));
  };

  it('signs in and returns to where the shopper was', async () => {
    const { fixture, calls, navigated, el } = await setup(() => Promise.resolve({ displayName: 'Ada Obi' }), '/checkout');
    TestBed.inject(Router).navigateByUrl = ((url: string) => (navigated.push(url), Promise.resolve(true))) as Router['navigateByUrl'];

    fill(el, 'email', 'ada@oreel.test');
    fill(el, 'password', 's3cret-pass');
    el.querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();

    expect(calls).toEqual([['ada@oreel.test', 's3cret-pass']]);
    expect(navigated.at(-1)).toBe('/checkout');
  });

  it('does not submit an incomplete form', async () => {
    const { fixture, calls, el } = await setup(() => Promise.resolve({}));

    el.querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();

    expect(calls).toEqual([]);
  });

  it("shows the API's reason when sign-in fails", async () => {
    const failure = new HttpErrorResponse({ status: 401, error: { detail: 'Email or password is incorrect.' } });
    const { fixture, el } = await setup(() => Promise.reject(failure));

    fill(el, 'email', 'ada@oreel.test');
    fill(el, 'password', 'wrong-pass1');
    el.querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();
    fixture.detectChanges();

    expect(el.querySelector('[role="alert"]')?.textContent).toContain('Email or password is incorrect.');
  });
});

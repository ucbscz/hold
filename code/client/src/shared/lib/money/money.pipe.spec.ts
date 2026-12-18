import { registerLocaleData } from '@angular/common';
import localeEs from '@angular/common/locales/es';
import { LOCALE_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { REGION } from '@shared/config';
import { MoneyPipe } from './money.pipe';

describe('MoneyPipe', () => {
  let pipe: MoneyPipe;

  beforeAll(() => registerLocaleData(localeEs));

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [{ provide: LOCALE_ID, useValue: REGION.angularLocale }],
    });
    pipe = TestBed.runInInjectionContext(() => new MoneyPipe());
  });

  it('formats amounts with two decimals and the region currency symbol', () => {
    expect(pipe.transform(1234.5)).toBe(`1.234,50 ${REGION.currencySymbol}`);
  });

  it('formats zero as an amount', () => {
    expect(pipe.transform(0)).toBe(`0,00 ${REGION.currencySymbol}`);
  });

  it('returns an empty value for missing amounts', () => {
    expect(pipe.transform(null)).toBe('');
    expect(pipe.transform(undefined)).toBe('');
  });
});

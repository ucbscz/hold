import { formatNumber } from '@angular/common';
import { inject, LOCALE_ID, Pipe, PipeTransform } from '@angular/core';
import { REGION } from '@shared/config';

@Pipe({ name: 'money' })
export class MoneyPipe implements PipeTransform {
  private readonly locale = inject(LOCALE_ID);

  transform(amount: number | null | undefined): string {
    if (amount === null || amount === undefined) return '';
    return `${formatNumber(amount, this.locale, '1.2-2')} ${REGION.currencySymbol}`;
  }
}
